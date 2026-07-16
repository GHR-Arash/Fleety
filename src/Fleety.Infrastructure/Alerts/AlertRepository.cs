using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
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
        return dbContext.Alerts.SingleOrDefaultAsync(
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

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
