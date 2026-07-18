using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Maintenance;

public sealed class MaintenanceRecordService(
    ICurrentOrganizationContext currentOrganization,
    IMaintenanceRecordRepository maintenanceRecords,
    IMaintenancePlanRepository maintenancePlans,
    IVehicleRepository vehicles,
    MaintenanceDueGenerationService dueGeneration)
{
    /// <summary>
    /// Lists maintenance records visible through the current vehicle-group scope.
    /// </summary>
    public async Task<IReadOnlyCollection<MaintenanceRecordDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        await dueGeneration.GenerateDueAsync(DateTimeOffset.UtcNow, cancellationToken);

        var results = await maintenanceRecords.ListByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .Where(CanAccessVehicleGroup)
            .OrderByDescending(record => record.ScheduledAt)
            .Select(ToDto)
            .ToArray();
    }

    /// <summary>
    /// Gets one maintenance record when it belongs to an accessible vehicle group.
    /// </summary>
    public async Task<ApplicationResult<MaintenanceRecordDto>> GetAsync(
        Guid maintenanceRecordId,
        CancellationToken cancellationToken = default)
    {
        var maintenanceRecord = await maintenanceRecords.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenanceRecordId(maintenanceRecordId),
            cancellationToken);

        return maintenanceRecord is null || !CanAccessVehicleGroup(maintenanceRecord)
            ? ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.NotFound("Maintenance record was not found."))
            : ApplicationResult<MaintenanceRecordDto>.Success(ToDto(maintenanceRecord));
    }

    /// <summary>
    /// Schedules a maintenance record against an active vehicle and compatible plan.
    /// </summary>
    public async Task<ApplicationResult<MaintenanceRecordDto>> CreateAsync(
        CreateMaintenanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var contextResult = await LoadCreateContextAsync(
            request.MaintenancePlanId,
            request.VehicleId,
            cancellationToken);
        if (!contextResult.IsSuccess)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(contextResult.Error!);
        }

        MaintenanceRecord maintenanceRecord;
        try
        {
            maintenanceRecord = new MaintenanceRecord(
                MaintenanceRecordId.New(),
                currentOrganization.OrganizationId,
                contextResult.Value.Plan.Id,
                contextResult.Value.Vehicle.Id,
                contextResult.Value.Vehicle.VehicleGroupId,
                request.ScheduledAt,
                request.Notes);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await maintenanceRecords.AddAsync(maintenanceRecord, cancellationToken);
        await maintenanceRecords.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenanceRecordDto>.Success(ToDto(maintenanceRecord));
    }

    /// <summary>
    /// Completes a scheduled record and advances the linked maintenance plan intervals.
    /// </summary>
    public async Task<ApplicationResult<MaintenanceRecordDto>> CompleteAsync(
        CompleteMaintenanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var maintenanceRecord = await maintenanceRecords.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenanceRecordId(request.MaintenanceRecordId),
            cancellationToken);
        if (maintenanceRecord is null || !CanAccessVehicleGroup(maintenanceRecord))
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.NotFound("Maintenance record was not found."));
        }

        var maintenancePlan = await maintenancePlans.GetByIdAsync(
            currentOrganization.OrganizationId,
            maintenanceRecord.MaintenancePlanId,
            cancellationToken);
        if (maintenancePlan is null || maintenancePlan.IsArchived)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.NotFound("Maintenance plan was not found."));
        }

        try
        {
            maintenanceRecord.Complete(
                request.CompletedAt,
                request.CompletedOdometerMeters,
                request.CompletedEngineHours,
                request.CostAmount,
                request.Notes);
            maintenancePlan.AdvanceAfterCompletion(
                request.CompletedAt,
                request.CompletedOdometerMeters,
                request.CompletedEngineHours);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.Conflict(exception.Message));
        }

        await maintenanceRecords.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenanceRecordDto>.Success(ToDto(maintenanceRecord));
    }

    /// <summary>
    /// Cancels a scheduled record while preserving the maintenance history row.
    /// </summary>
    public async Task<ApplicationResult<MaintenanceRecordDto>> CancelAsync(
        CancelMaintenanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var maintenanceRecord = await maintenanceRecords.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenanceRecordId(request.MaintenanceRecordId),
            cancellationToken);
        if (maintenanceRecord is null || !CanAccessVehicleGroup(maintenanceRecord))
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.NotFound("Maintenance record was not found."));
        }

        try
        {
            maintenanceRecord.Cancel(request.Notes);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<MaintenanceRecordDto>.Failure(ApplicationError.Conflict(exception.Message));
        }

        await maintenanceRecords.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenanceRecordDto>.Success(ToDto(maintenanceRecord));
    }

    private async Task<ApplicationResult<MaintenanceCreateContext>> LoadCreateContextAsync(
        Guid maintenancePlanId,
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var maintenancePlan = await maintenancePlans.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenancePlanId(maintenancePlanId),
            cancellationToken);
        if (maintenancePlan is null || maintenancePlan.IsArchived || maintenancePlan.Status != MaintenancePlanStatuses.Active)
        {
            return ApplicationResult<MaintenanceCreateContext>.Failure(ApplicationError.NotFound("Maintenance plan was not found."));
        }

        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleId(vehicleId),
            cancellationToken);
        if (vehicle is null || vehicle.IsArchived || !CanAccessVehicleGroup(vehicle.VehicleGroupId))
        {
            return ApplicationResult<MaintenanceCreateContext>.Failure(ApplicationError.NotFound("Vehicle was not found."));
        }

        var planCoversVehicleGroup = maintenancePlan.VehicleGroupAssignments.Any(assignment =>
            assignment.VehicleGroupId == vehicle.VehicleGroupId);
        if (!planCoversVehicleGroup)
        {
            return ApplicationResult<MaintenanceCreateContext>.Failure(
                ApplicationError.Validation("Maintenance plan is not assigned to the vehicle group."));
        }

        return ApplicationResult<MaintenanceCreateContext>.Success(new(maintenancePlan, vehicle));
    }

    private bool CanAccessVehicleGroup(MaintenanceRecord maintenanceRecord) =>
        CanAccessVehicleGroup(maintenanceRecord.VehicleGroupId);

    private bool CanAccessVehicleGroup(VehicleGroupId vehicleGroupId) =>
        currentOrganization.VehicleGroupIds.Count == 0
        || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);

    private static MaintenanceRecordDto ToDto(MaintenanceRecord maintenanceRecord) =>
        new(
            maintenanceRecord.Id.Value,
            maintenanceRecord.OrganizationId.Value,
            maintenanceRecord.MaintenancePlanId.Value,
            maintenanceRecord.VehicleId.Value,
            maintenanceRecord.VehicleGroupId.Value,
            maintenanceRecord.ScheduledAt,
            maintenanceRecord.CompletedAt,
            maintenanceRecord.CompletedOdometerMeters,
            maintenanceRecord.CompletedEngineHours,
            maintenanceRecord.CostAmount,
            maintenanceRecord.Notes,
            maintenanceRecord.Status,
            maintenanceRecord.CreatedAt,
            maintenanceRecord.UpdatedAt,
            maintenanceRecord.CancelledAt);

    private sealed record MaintenanceCreateContext(MaintenancePlan Plan, Vehicle Vehicle);
}
