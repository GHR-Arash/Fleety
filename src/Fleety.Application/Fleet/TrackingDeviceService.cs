using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Fleet;

public sealed class TrackingDeviceService(
    ICurrentOrganizationContext currentOrganization,
    ITrackingDeviceRepository devices,
    ITrackingDeviceSecretService secrets,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<TrackingDeviceSecretDto>> CreateAsync(
        CreateTrackingDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateExternalDeviceId(request.ExternalDeviceId)
            ?? ValidateProtocol(request.Protocol);
        if (validationError is not null)
        {
            return ApplicationResult<TrackingDeviceSecretDto>.Failure(validationError);
        }

        var externalDeviceId = request.ExternalDeviceId.Trim();
        if (await devices.ExistsActiveExternalDeviceIdAsync(
                currentOrganization.OrganizationId,
                externalDeviceId,
                excludedDeviceId: null,
                cancellationToken))
        {
            return ApplicationResult<TrackingDeviceSecretDto>.Failure(
                ApplicationError.Conflict("An active tracking device with this external device ID already exists."));
        }

        var plaintextSecret = secrets.GenerateSecret();
        var secretHash = secrets.HashSecret(plaintextSecret);

        TrackingDevice device;
        try
        {
            device = new TrackingDevice(
                TrackingDeviceId.New(),
                currentOrganization.OrganizationId,
                externalDeviceId,
                request.Protocol,
                secretHash);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<TrackingDeviceSecretDto>.Failure(
                ApplicationError.Validation(exception.Message));
        }

        await devices.AddAsync(device, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.TrackingDeviceCreated,
            AuditTargetTypes.TrackingDevice,
            device.Id.Value,
            TrackingDeviceMetadata(device),
            cancellationToken);
        await devices.SaveChangesAsync(cancellationToken);

        return ApplicationResult<TrackingDeviceSecretDto>.Success(
            new TrackingDeviceSecretDto(ToDto(device), plaintextSecret));
    }

    public async Task<IReadOnlyCollection<TrackingDeviceDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await devices.ListNonArchivedByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .OrderBy(device => device.ExternalDeviceId, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<ApplicationResult<TrackingDeviceDto>> GetAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        var device = await devices.GetByIdAsync(
            currentOrganization.OrganizationId,
            new TrackingDeviceId(deviceId),
            cancellationToken);

        return device is null
            ? ApplicationResult<TrackingDeviceDto>.Failure(ApplicationError.NotFound("Tracking device was not found."))
            : ApplicationResult<TrackingDeviceDto>.Success(ToDto(device));
    }

    public async Task<ApplicationResult<TrackingDeviceDto>> UpdateStatusAsync(
        UpdateTrackingDeviceStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var device = await devices.GetByIdAsync(
            currentOrganization.OrganizationId,
            new TrackingDeviceId(request.TrackingDeviceId),
            cancellationToken);

        if (device is null || device.IsArchived)
        {
            return ApplicationResult<TrackingDeviceDto>.Failure(
                ApplicationError.NotFound("Tracking device was not found."));
        }

        switch (request.Status)
        {
            case TrackingDeviceStatuses.Active:
                if (await devices.ExistsActiveExternalDeviceIdAsync(
                        currentOrganization.OrganizationId,
                        device.ExternalDeviceId,
                        device.Id,
                        cancellationToken))
                {
                    return ApplicationResult<TrackingDeviceDto>.Failure(
                        ApplicationError.Conflict("An active tracking device with this external device ID already exists."));
                }

                device.Activate();
                break;
            case TrackingDeviceStatuses.Inactive:
                device.Deactivate();
                break;
            default:
                return ApplicationResult<TrackingDeviceDto>.Failure(
                    ApplicationError.Validation("Tracking device status must be Active or Inactive."));
        }

        await auditWriter.RecordAsync(
            AuditActions.TrackingDeviceStatusChanged,
            AuditTargetTypes.TrackingDevice,
            device.Id.Value,
            TrackingDeviceMetadata(device),
            cancellationToken);
        await devices.SaveChangesAsync(cancellationToken);

        return ApplicationResult<TrackingDeviceDto>.Success(ToDto(device));
    }

    public async Task<ApplicationResult<TrackingDeviceSecretDto>> RotateSecretAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        var device = await devices.GetByIdAsync(
            currentOrganization.OrganizationId,
            new TrackingDeviceId(deviceId),
            cancellationToken);

        if (device is null || device.IsArchived)
        {
            return ApplicationResult<TrackingDeviceSecretDto>.Failure(
                ApplicationError.NotFound("Tracking device was not found."));
        }

        var plaintextSecret = secrets.GenerateSecret();
        device.ReplaceSecretHash(secrets.HashSecret(plaintextSecret));
        await auditWriter.RecordAsync(
            AuditActions.TrackingDeviceSecretRotated,
            AuditTargetTypes.TrackingDevice,
            device.Id.Value,
            TrackingDeviceMetadata(device),
            cancellationToken);
        await devices.SaveChangesAsync(cancellationToken);

        return ApplicationResult<TrackingDeviceSecretDto>.Success(
            new TrackingDeviceSecretDto(ToDto(device), plaintextSecret));
    }

    private static ApplicationError? ValidateExternalDeviceId(string externalDeviceId)
    {
        if (string.IsNullOrWhiteSpace(externalDeviceId))
        {
            return ApplicationError.Validation("External device ID is required.");
        }

        return externalDeviceId.Trim().Length > TrackingDevice.ExternalDeviceIdMaxLength
            ? ApplicationError.Validation(
                $"External device ID cannot exceed {TrackingDevice.ExternalDeviceIdMaxLength} characters.")
            : null;
    }

    private static ApplicationError? ValidateProtocol(string protocol)
    {
        if (string.IsNullOrWhiteSpace(protocol))
        {
            return ApplicationError.Validation("Tracking device protocol is required.");
        }

        return protocol.Trim().Length > TrackingDevice.ProtocolMaxLength
            ? ApplicationError.Validation(
                $"Tracking device protocol cannot exceed {TrackingDevice.ProtocolMaxLength} characters.")
            : null;
    }

    private static IReadOnlyDictionary<string, object?> TrackingDeviceMetadata(TrackingDevice device) =>
        new Dictionary<string, object?>
        {
            ["externalDeviceId"] = device.ExternalDeviceId,
            ["protocol"] = device.Protocol,
            ["status"] = device.Status,
            ["lastSeenAt"] = device.LastSeenAt,
            ["archivedAt"] = device.ArchivedAt
        };

    private static TrackingDeviceDto ToDto(TrackingDevice device) =>
        new(
            device.Id.Value,
            device.OrganizationId.Value,
            device.ExternalDeviceId,
            device.Protocol,
            device.Status,
            device.CreatedAt,
            device.UpdatedAt,
            device.LastSeenAt,
            device.ArchivedAt);
}
