using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertRepository
{
    Task AddAsync(Alert alert, CancellationToken cancellationToken);

    Task<Alert?> GetByIdAsync(
        OrganizationId organizationId,
        AlertId alertId,
        CancellationToken cancellationToken);

    Task<bool> ExistsBySourceAsync(
        OrganizationId organizationId,
        string sourceType,
        Guid sourceEventId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Checks whether an active alert already suppresses a matching rule event.
    /// </summary>
    Task<bool> ExistsActiveWithinSuppressionWindowAsync(
        OrganizationId organizationId,
        AlertRuleId alertRuleId,
        VehicleId vehicleId,
        GeofenceId? geofenceId,
        string sourceType,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
