using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Maintenance;

public sealed class MaintenancePlanService(
    ICurrentOrganizationContext currentOrganization,
    IMaintenancePlanRepository maintenancePlans,
    IVehicleGroupRepository vehicleGroups)
{
    /// <summary>
    /// Lists non-archived maintenance plans visible to the current organization context.
    /// </summary>
    public async Task<IReadOnlyCollection<MaintenancePlanDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await maintenancePlans.ListNonArchivedByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .Where(CanReadPlan)
            .OrderBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    /// <summary>
    /// Gets one visible maintenance plan by ID for the current organization context.
    /// </summary>
    public async Task<ApplicationResult<MaintenancePlanDto>> GetAsync(
        Guid maintenancePlanId,
        CancellationToken cancellationToken = default)
    {
        var maintenancePlan = await maintenancePlans.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenancePlanId(maintenancePlanId),
            cancellationToken);

        return maintenancePlan is null || maintenancePlan.IsArchived || !CanReadPlan(maintenancePlan)
            ? ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.NotFound("Maintenance plan was not found."))
            : ApplicationResult<MaintenancePlanDto>.Success(ToDto(maintenancePlan));
    }

    /// <summary>
    /// Creates a maintenance plan after validating group ownership and schedule triggers.
    /// </summary>
    public async Task<ApplicationResult<MaintenancePlanDto>> CreateAsync(
        CreateMaintenancePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        MaintenancePlan maintenancePlan;
        try
        {
            maintenancePlan = new MaintenancePlan(
                MaintenancePlanId.New(),
                currentOrganization.OrganizationId,
                request.Name,
                request.Description,
                request.IntervalDays,
                request.IntervalOdometerMeters,
                request.IntervalEngineHours,
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await maintenancePlans.AddAsync(maintenancePlan, cancellationToken);
        await maintenancePlans.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenancePlanDto>.Success(ToDto(maintenancePlan));
    }

    /// <summary>
    /// Updates a maintenance plan when the caller can manage all existing assigned groups.
    /// </summary>
    public async Task<ApplicationResult<MaintenancePlanDto>> UpdateAsync(
        UpdateMaintenancePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var maintenancePlan = await maintenancePlans.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenancePlanId(request.MaintenancePlanId),
            cancellationToken);
        if (maintenancePlan is null || maintenancePlan.IsArchived || !CanWritePlan(maintenancePlan))
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.NotFound("Maintenance plan was not found."));
        }

        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        try
        {
            maintenancePlan.UpdateDetails(
                request.Name,
                request.Description,
                request.IntervalDays,
                request.IntervalOdometerMeters,
                request.IntervalEngineHours,
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await maintenancePlans.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenancePlanDto>.Success(ToDto(maintenancePlan));
    }

    /// <summary>
    /// Changes maintenance plan lifecycle status when all assigned groups are manageable.
    /// </summary>
    public async Task<ApplicationResult<MaintenancePlanDto>> ChangeStatusAsync(
        ChangeMaintenancePlanStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var maintenancePlan = await maintenancePlans.GetByIdAsync(
            currentOrganization.OrganizationId,
            new MaintenancePlanId(request.MaintenancePlanId),
            cancellationToken);
        if (maintenancePlan is null || maintenancePlan.IsArchived || !CanWritePlan(maintenancePlan))
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.NotFound("Maintenance plan was not found."));
        }

        if (request.Status is not (
            MaintenancePlanStatuses.Active
            or MaintenancePlanStatuses.Inactive
            or MaintenancePlanStatuses.Archived))
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(
                ApplicationError.Validation("Maintenance plan status must be Active, Inactive, or Archived."));
        }

        try
        {
            maintenancePlan.ChangeStatus(request.Status);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<MaintenancePlanDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await maintenancePlans.SaveChangesAsync(cancellationToken);

        return ApplicationResult<MaintenancePlanDto>.Success(ToDto(maintenancePlan));
    }

    private async Task<ApplicationResult<IReadOnlyCollection<VehicleGroupId>>> ValidateVehicleGroupIdsAsync(
        IReadOnlyCollection<Guid> requestedVehicleGroupIds,
        CancellationToken cancellationToken)
    {
        if (requestedVehicleGroupIds.Count == 0)
        {
            return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                ApplicationError.Validation("At least one vehicle group is required."));
        }

        var vehicleGroupIds = requestedVehicleGroupIds
            .Distinct()
            .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
            .ToArray();

        if (currentOrganization.VehicleGroupIds.Count > 0
            && vehicleGroupIds.Any(vehicleGroupId => !currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value)))
        {
            return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                ApplicationError.NotFound("Vehicle group was not found."));
        }

        foreach (var vehicleGroupId in vehicleGroupIds)
        {
            var vehicleGroup = await vehicleGroups.GetByIdAsync(
                currentOrganization.OrganizationId,
                vehicleGroupId,
                cancellationToken);
            if (vehicleGroup is null)
            {
                return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                    ApplicationError.Validation("Vehicle group was not found."));
            }
        }

        return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Success(vehicleGroupIds);
    }

    private bool CanReadPlan(MaintenancePlan maintenancePlan)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || maintenancePlan.VehicleGroupAssignments.Any(assignment =>
                currentOrganization.VehicleGroupIds.Contains(assignment.VehicleGroupId.Value));
    }

    private bool CanWritePlan(MaintenancePlan maintenancePlan)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || maintenancePlan.VehicleGroupAssignments.All(assignment =>
                currentOrganization.VehicleGroupIds.Contains(assignment.VehicleGroupId.Value));
    }

    private static MaintenancePlanDto ToDto(MaintenancePlan maintenancePlan) =>
        new(
            maintenancePlan.Id.Value,
            maintenancePlan.OrganizationId.Value,
            maintenancePlan.Name,
            maintenancePlan.Description,
            maintenancePlan.IntervalDays,
            maintenancePlan.IntervalOdometerMeters,
            maintenancePlan.IntervalEngineHours,
            maintenancePlan.NextDueAt,
            maintenancePlan.NextDueOdometerMeters,
            maintenancePlan.NextDueEngineHours,
            maintenancePlan.Status,
            maintenancePlan.VehicleGroupAssignments
                .Select(assignment => assignment.VehicleGroupId.Value)
                .ToArray(),
            maintenancePlan.CreatedAt,
            maintenancePlan.UpdatedAt,
            maintenancePlan.ArchivedAt);
}
