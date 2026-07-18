using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Maintenance;

public sealed class MaintenanceDueGenerationService(
    ICurrentOrganizationContext currentOrganization,
    IMaintenancePlanRepository maintenancePlans,
    IMaintenanceRecordRepository maintenanceRecords,
    IVehicleRepository vehicles)
{
    /// <summary>
    /// Schedules missing maintenance records for active plans whose due markers have been reached.
    /// </summary>
    public async Task<MaintenanceDueGenerationResult> GenerateDueAsync(
        DateTimeOffset evaluatedAt,
        CancellationToken cancellationToken = default)
    {
        var plans = await maintenancePlans.ListNonArchivedByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);
        var activePlans = plans
            .Where(plan => plan.Status == MaintenancePlanStatuses.Active)
            .Where(CanReadPlan)
            .ToArray();
        if (activePlans.Length == 0)
        {
            return new MaintenanceDueGenerationResult(0);
        }

        var activeVehicles = await vehicles.ListActiveByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);
        var existingRecords = await maintenanceRecords.ListByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);
        var scheduledKeys = existingRecords
            .Where(record => record.Status == MaintenanceRecordStatuses.Scheduled)
            .Select(record => (record.MaintenancePlanId, record.VehicleId))
            .ToHashSet();

        var createdCount = 0;
        foreach (var plan in activePlans)
        {
            var assignedGroupIds = plan.VehicleGroupAssignments
                .Select(assignment => assignment.VehicleGroupId)
                .ToHashSet();
            foreach (var vehicle in activeVehicles.Where(vehicle => assignedGroupIds.Contains(vehicle.VehicleGroupId)))
            {
                if (!CanAccessVehicleGroup(vehicle.VehicleGroupId)
                    || scheduledKeys.Contains((plan.Id, vehicle.Id))
                    || !IsDue(plan, vehicle, evaluatedAt))
                {
                    continue;
                }

                var scheduledAt = plan.NextDueAt is not null && plan.NextDueAt <= evaluatedAt
                    ? plan.NextDueAt.Value
                    : evaluatedAt;
                var record = new MaintenanceRecord(
                    MaintenanceRecordId.New(),
                    currentOrganization.OrganizationId,
                    plan.Id,
                    vehicle.Id,
                    vehicle.VehicleGroupId,
                    scheduledAt,
                    "Automatically generated from due maintenance plan.");

                await maintenanceRecords.AddAsync(record, cancellationToken);
                scheduledKeys.Add((plan.Id, vehicle.Id));
                createdCount++;
            }
        }

        if (createdCount > 0)
        {
            await maintenanceRecords.SaveChangesAsync(cancellationToken);
        }

        return new MaintenanceDueGenerationResult(createdCount);
    }

    private bool CanReadPlan(MaintenancePlan maintenancePlan) =>
        currentOrganization.VehicleGroupIds.Count == 0
        || maintenancePlan.VehicleGroupAssignments.Any(assignment =>
            currentOrganization.VehicleGroupIds.Contains(assignment.VehicleGroupId.Value));

    private bool CanAccessVehicleGroup(VehicleGroupId vehicleGroupId) =>
        currentOrganization.VehicleGroupIds.Count == 0
        || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);

    private static bool IsDue(MaintenancePlan plan, Vehicle vehicle, DateTimeOffset evaluatedAt) =>
        (plan.NextDueAt is not null && plan.NextDueAt <= evaluatedAt)
        || (plan.NextDueOdometerMeters is not null
            && vehicle.Odometer is not null
            && vehicle.Odometer >= plan.NextDueOdometerMeters)
        || (plan.NextDueEngineHours is not null
            && vehicle.EngineHours is not null
            && vehicle.EngineHours >= plan.NextDueEngineHours);
}

public sealed record MaintenanceDueGenerationResult(int CreatedCount);
