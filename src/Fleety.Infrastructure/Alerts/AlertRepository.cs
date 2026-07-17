using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Alerts;

public sealed class AlertRepository(FleetyDbContext dbContext) : IAlertRepository
{
    public async Task AddAsync(Alert alert, CancellationToken cancellationToken)
    {
        await dbContext.Alerts.AddAsync(alert, cancellationToken);
    }

    public Task<Alert?> GetByIdAsync(
        OrganizationId organizationId,
        AlertId alertId,
        CancellationToken cancellationToken)
    {
        return dbContext.Alerts
            .Include(alert => alert.Notes)
            .SingleOrDefaultAsync(
            alert => alert.OrganizationId == organizationId && alert.Id == alertId,
            cancellationToken);
    }

    public Task<bool> ExistsBySourceAsync(
        OrganizationId organizationId,
        string sourceType,
        Guid sourceEventId,
        CancellationToken cancellationToken)
    {
        return dbContext.Alerts.AnyAsync(
            alert =>
                alert.OrganizationId == organizationId
                && alert.SourceType == sourceType
                && alert.SourceEventId == sourceEventId,
            cancellationToken);
    }

    public Task<bool> ExistsActiveWithinSuppressionWindowAsync(
        OrganizationId organizationId,
        AlertRuleId alertRuleId,
        VehicleId vehicleId,
        GeofenceId? geofenceId,
        string sourceType,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        string[] activeStatuses = [AlertStatuses.Open, AlertStatuses.Acknowledged];

        return dbContext.Alerts
            .Where(alert =>
                alert.OrganizationId == organizationId
                && alert.VehicleId == vehicleId
                && alert.SourceType == sourceType)
            .Where(alert => activeStatuses.Contains(alert.Status))
            .AsAsyncEnumerable()
            .AnyAsync(alert =>
                alert.AlertRuleId == alertRuleId
                && alert.GeofenceId == geofenceId
                && alert.OccurredAt >= from
                && alert.OccurredAt <= to,
                cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
