using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Alerts;

public sealed class AlertRuleRepository(FleetyDbContext dbContext) : IAlertRuleRepository
{
    public async Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken)
    {
        await dbContext.AlertRules.AddAsync(alertRule, cancellationToken);
    }

    public Task<AlertRule?> GetByIdAsync(
        OrganizationId organizationId,
        AlertRuleId alertRuleId,
        CancellationToken cancellationToken)
    {
        return dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .SingleOrDefaultAsync(
                alertRule =>
                    alertRule.OrganizationId == organizationId
                    && alertRule.Id == alertRuleId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .Where(alertRule =>
                alertRule.OrganizationId == organizationId
                && alertRule.Status != AlertRuleStatuses.Archived)
            .OrderBy(alertRule => alertRule.Name)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .Where(alertRule =>
                alertRule.OrganizationId == organizationId
                && alertRule.RuleType == AlertRuleTypes.GeofenceEvent
                && alertRule.Status == AlertRuleStatuses.Active
                && alertRule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
            .OrderBy(alertRule => alertRule.Name)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .Where(alertRule =>
                alertRule.OrganizationId == organizationId
                && alertRule.RuleType == AlertRuleTypes.Overspeed
                && alertRule.Status == AlertRuleStatuses.Active
                && alertRule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
            .OrderBy(alertRule => alertRule.Name)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .Where(alertRule =>
                alertRule.OrganizationId == organizationId
                && alertRule.RuleType == AlertRuleTypes.Idle
                && alertRule.Status == AlertRuleStatuses.Active
                && alertRule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
            .OrderBy(alertRule => alertRule.Name)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AlertRules
            .Include(alertRule => alertRule.VehicleGroupAssignments)
            .Where(alertRule =>
                alertRule.OrganizationId == organizationId
                && alertRule.RuleType == AlertRuleTypes.Offline
                && alertRule.Status == AlertRuleStatuses.Active
                && alertRule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
            .OrderBy(alertRule => alertRule.Name)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
