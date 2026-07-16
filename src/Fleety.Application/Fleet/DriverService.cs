using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Fleet;

public sealed class DriverService(
    ICurrentOrganizationContext currentOrganization,
    IDriverRepository drivers,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<DriverDto>> CreateAsync(
        CreateDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateDisplayName(request.DisplayName);
        if (validationError is not null)
        {
            return ApplicationResult<DriverDto>.Failure(validationError);
        }

        Driver driver;
        try
        {
            driver = new Driver(
                DriverId.New(),
                currentOrganization.OrganizationId,
                request.DisplayName,
                request.Email,
                request.PhoneNumber,
                request.LicenseNumber,
                request.LicenseExpiresOn);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<DriverDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await drivers.AddAsync(driver, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.DriverCreated,
            AuditTargetTypes.Driver,
            driver.Id.Value,
            DriverMetadata(driver),
            cancellationToken);
        await drivers.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverDto>.Success(ToDto(driver));
    }

    public async Task<IReadOnlyCollection<DriverDto>> ListActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await drivers.ListActiveByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .OrderBy(driver => driver.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<ApplicationResult<DriverDto>> GetAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverId(driverId),
            cancellationToken);

        return driver is null
            ? ApplicationResult<DriverDto>.Failure(ApplicationError.NotFound("Driver was not found."))
            : ApplicationResult<DriverDto>.Success(ToDto(driver));
    }

    public async Task<ApplicationResult<DriverDto>> UpdateAsync(
        UpdateDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateDisplayName(request.DisplayName);
        if (validationError is not null)
        {
            return ApplicationResult<DriverDto>.Failure(validationError);
        }

        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverId(request.DriverId),
            cancellationToken);

        if (driver is null || driver.IsArchived)
        {
            return ApplicationResult<DriverDto>.Failure(ApplicationError.NotFound("Driver was not found."));
        }

        try
        {
            driver.UpdateProfile(
                request.DisplayName,
                request.Email,
                request.PhoneNumber,
                request.LicenseNumber,
                request.LicenseExpiresOn);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<DriverDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await auditWriter.RecordAsync(
            AuditActions.DriverUpdated,
            AuditTargetTypes.Driver,
            driver.Id.Value,
            DriverMetadata(driver),
            cancellationToken);
        await drivers.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverDto>.Success(ToDto(driver));
    }

    public async Task<ApplicationResult<DriverDto>> UpdateStatusAsync(
        UpdateDriverStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverId(request.DriverId),
            cancellationToken);

        if (driver is null || driver.IsArchived)
        {
            return ApplicationResult<DriverDto>.Failure(ApplicationError.NotFound("Driver was not found."));
        }

        switch (request.Status)
        {
            case DriverStatuses.Active:
                driver.Activate();
                break;
            case DriverStatuses.Suspended:
                driver.Suspend();
                break;
            default:
                return ApplicationResult<DriverDto>.Failure(
                    ApplicationError.Validation("Driver status must be Active or Suspended."));
        }

        await auditWriter.RecordAsync(
            AuditActions.DriverStatusChanged,
            AuditTargetTypes.Driver,
            driver.Id.Value,
            DriverMetadata(driver),
            cancellationToken);
        await drivers.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverDto>.Success(ToDto(driver));
    }

    public async Task<ApplicationResult<DriverDto>> ArchiveAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverId(driverId),
            cancellationToken);

        if (driver is null || driver.IsArchived)
        {
            return ApplicationResult<DriverDto>.Failure(ApplicationError.NotFound("Driver was not found."));
        }

        driver.Archive();
        await auditWriter.RecordAsync(
            AuditActions.DriverArchived,
            AuditTargetTypes.Driver,
            driver.Id.Value,
            DriverMetadata(driver),
            cancellationToken);
        await drivers.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverDto>.Success(ToDto(driver));
    }

    private static ApplicationError? ValidateDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return ApplicationError.Validation("Driver display name is required.");
        }

        return displayName.Trim().Length > Driver.DisplayNameMaxLength
            ? ApplicationError.Validation(
                $"Driver display name cannot exceed {Driver.DisplayNameMaxLength} characters.")
            : null;
    }

    private static IReadOnlyDictionary<string, object?> DriverMetadata(Driver driver) =>
        new Dictionary<string, object?>
        {
            ["displayName"] = driver.DisplayName,
            ["status"] = driver.Status,
            ["archivedAt"] = driver.ArchivedAt
        };

    private static DriverDto ToDto(Driver driver) =>
        new(
            driver.Id.Value,
            driver.OrganizationId.Value,
            driver.DisplayName,
            driver.Email,
            driver.PhoneNumber,
            driver.LicenseNumber,
            driver.LicenseExpiresOn,
            driver.Status,
            driver.CreatedAt,
            driver.UpdatedAt,
            driver.ArchivedAt);
}
