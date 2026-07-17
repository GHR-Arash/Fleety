using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertRuleRepository
{
    Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken);

    Task<AlertRule?> GetByIdAsync(
        OrganizationId organizationId,
        AlertRuleId alertRuleId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lists active geofence event rules assigned to a vehicle group.
    /// </summary>
    Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lists active overspeed rules assigned to a vehicle group.
    /// </summary>
    Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lists active offline rules assigned to a vehicle group.
    /// </summary>
    Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
