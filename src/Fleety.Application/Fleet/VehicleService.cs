using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Fleet;

public sealed class VehicleService(
    ICurrentOrganizationContext currentOrganization,
    IVehicleRepository vehicles,
    IVehicleGroupRepository vehicleGroups,
    IMaintenanceRecordRepository maintenanceRecords,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<VehicleDto>> CreateAsync(
        CreateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidatePlateNumber(request.PlateNumber);
        if (validationError is not null)
        {
            return ApplicationResult<VehicleDto>.Failure(validationError);
        }

        var vehicleGroupId = new VehicleGroupId(request.VehicleGroupId);
        if (!await VehicleGroupExistsAsync(vehicleGroupId, cancellationToken))
        {
            return ApplicationResult<VehicleDto>.Failure(
                ApplicationError.Validation("Vehicle group was not found."));
        }

        var plateNumber = request.PlateNumber.Trim();
        if (await vehicles.ExistsActivePlateAsync(
                currentOrganization.OrganizationId,
                plateNumber,
                excludedVehicleId: null,
                cancellationToken))
        {
            return ApplicationResult<VehicleDto>.Failure(
                ApplicationError.Conflict("An active vehicle with this plate number already exists."));
        }

        Vehicle vehicle;
        try
        {
            vehicle = new Vehicle(
                VehicleId.New(),
                currentOrganization.OrganizationId,
                vehicleGroupId,
                plateNumber,
                request.Vin,
                request.Manufacturer,
                request.Model,
                request.ProductionYear,
                request.Type,
                request.FuelType,
                request.Odometer,
                request.EngineHours,
                request.Capacity);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<VehicleDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await vehicles.AddAsync(vehicle, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.VehicleCreated,
            AuditTargetTypes.Vehicle,
            vehicle.Id.Value,
            VehicleMetadata(vehicle),
            cancellationToken);
        await vehicles.SaveChangesAsync(cancellationToken);

        return ApplicationResult<VehicleDto>.Success(ToDto(vehicle));
    }

    public async Task<IReadOnlyCollection<VehicleDto>> ListActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await vehicles.ListActiveByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);
        var unavailableVehicles = await ListUnavailableVehiclesAsync(cancellationToken);

        return results
            .OrderBy(vehicle => vehicle.PlateNumber, StringComparer.OrdinalIgnoreCase)
            .Select(vehicle => ToDto(
                vehicle,
                unavailableVehicles.TryGetValue(vehicle.Id.Value, out var scheduledAt) ? scheduledAt : null))
            .ToArray();
    }

    public async Task<ApplicationResult<VehicleDto>> GetAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleId(vehicleId),
            cancellationToken);

        return vehicle is null
            ? ApplicationResult<VehicleDto>.Failure(ApplicationError.NotFound("Vehicle was not found."))
            : ApplicationResult<VehicleDto>.Success(ToDto(
                vehicle,
                (await ListUnavailableVehiclesAsync(cancellationToken)).TryGetValue(vehicle.Id.Value, out var scheduledAt)
                    ? scheduledAt
                    : null));
    }

    public async Task<ApplicationResult<VehicleDto>> UpdateAsync(
        UpdateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidatePlateNumber(request.PlateNumber);
        if (validationError is not null)
        {
            return ApplicationResult<VehicleDto>.Failure(validationError);
        }

        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleId(request.VehicleId),
            cancellationToken);

        if (vehicle is null || vehicle.IsArchived)
        {
            return ApplicationResult<VehicleDto>.Failure(ApplicationError.NotFound("Vehicle was not found."));
        }

        var vehicleGroupId = new VehicleGroupId(request.VehicleGroupId);
        if (!await VehicleGroupExistsAsync(vehicleGroupId, cancellationToken))
        {
            return ApplicationResult<VehicleDto>.Failure(
                ApplicationError.Validation("Vehicle group was not found."));
        }

        var plateNumber = request.PlateNumber.Trim();
        if (await vehicles.ExistsActivePlateAsync(
                currentOrganization.OrganizationId,
                plateNumber,
                vehicle.Id,
                cancellationToken))
        {
            return ApplicationResult<VehicleDto>.Failure(
                ApplicationError.Conflict("An active vehicle with this plate number already exists."));
        }

        try
        {
            vehicle.UpdateDetails(
                vehicleGroupId,
                plateNumber,
                request.Vin,
                request.Manufacturer,
                request.Model,
                request.ProductionYear,
                request.Type,
                request.FuelType,
                request.Odometer,
                request.EngineHours,
                request.Capacity);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<VehicleDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await auditWriter.RecordAsync(
            AuditActions.VehicleUpdated,
            AuditTargetTypes.Vehicle,
            vehicle.Id.Value,
            VehicleMetadata(vehicle),
            cancellationToken);
        await vehicles.SaveChangesAsync(cancellationToken);

        return ApplicationResult<VehicleDto>.Success(ToDto(vehicle));
    }

    public async Task<ApplicationResult<VehicleDto>> ArchiveAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleId(vehicleId),
            cancellationToken);

        if (vehicle is null || vehicle.IsArchived)
        {
            return ApplicationResult<VehicleDto>.Failure(ApplicationError.NotFound("Vehicle was not found."));
        }

        vehicle.Archive();
        await auditWriter.RecordAsync(
            AuditActions.VehicleArchived,
            AuditTargetTypes.Vehicle,
            vehicle.Id.Value,
            VehicleMetadata(vehicle),
            cancellationToken);
        await vehicles.SaveChangesAsync(cancellationToken);

        return ApplicationResult<VehicleDto>.Success(ToDto(vehicle));
    }

    private async Task<bool> VehicleGroupExistsAsync(
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return await vehicleGroups.GetByIdAsync(
            currentOrganization.OrganizationId,
            vehicleGroupId,
            cancellationToken) is not null;
    }

    /// <summary>
    /// Finds vehicles with due scheduled maintenance that has not yet been completed or cancelled.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> ListUnavailableVehiclesAsync(
        CancellationToken cancellationToken)
    {
        var evaluatedAt = DateTimeOffset.UtcNow;
        var records = await maintenanceRecords.ListByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return records
            .Where(record => record.Status == MaintenanceRecordStatuses.Scheduled && record.ScheduledAt <= evaluatedAt)
            .Where(record =>
                currentOrganization.VehicleGroupIds.Count == 0
                || currentOrganization.VehicleGroupIds.Contains(record.VehicleGroupId.Value))
            .GroupBy(record => record.VehicleId.Value)
            .ToDictionary(group => group.Key, group => group.Min(record => record.ScheduledAt));
    }

    private static ApplicationError? ValidatePlateNumber(string plateNumber)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
        {
            return ApplicationError.Validation("Vehicle plate number is required.");
        }

        return plateNumber.Trim().Length > Vehicle.PlateNumberMaxLength
            ? ApplicationError.Validation(
                $"Vehicle plate number cannot exceed {Vehicle.PlateNumberMaxLength} characters.")
            : null;
    }

    private static IReadOnlyDictionary<string, object?> VehicleMetadata(Vehicle vehicle) =>
        new Dictionary<string, object?>
        {
            ["vehicleGroupId"] = vehicle.VehicleGroupId.Value,
            ["plateNumber"] = vehicle.PlateNumber,
            ["status"] = vehicle.Status,
            ["archivedAt"] = vehicle.ArchivedAt
        };

    private static VehicleDto ToDto(Vehicle vehicle, DateTimeOffset? nextMaintenanceScheduledAt = null) =>
        new(
            vehicle.Id.Value,
            vehicle.OrganizationId.Value,
            vehicle.VehicleGroupId.Value,
            vehicle.PlateNumber,
            vehicle.Vin,
            vehicle.Manufacturer,
            vehicle.Model,
            vehicle.ProductionYear,
            vehicle.Type,
            vehicle.FuelType,
            vehicle.Odometer,
            vehicle.EngineHours,
            vehicle.Capacity,
            vehicle.Status,
            vehicle.CreatedAt,
            vehicle.UpdatedAt,
            vehicle.ArchivedAt,
            nextMaintenanceScheduledAt is not null,
            nextMaintenanceScheduledAt);
}
