using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Alerts;

public sealed class AlertNotificationRepository(FleetyDbContext dbContext) : IAlertNotificationRepository
{
    public async Task AddAsync(AlertNotification notification, CancellationToken cancellationToken)
    {
        await dbContext.AlertNotifications.AddAsync(notification, cancellationToken);
    }

    public Task<AlertNotification?> GetByIdAsync(
        OrganizationId organizationId,
        AlertNotificationId notificationId,
        CancellationToken cancellationToken)
    {
        return dbContext.AlertNotifications.SingleOrDefaultAsync(
            notification => notification.OrganizationId == organizationId && notification.Id == notificationId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<AlertNotification>> ListAsync(
        OrganizationId organizationId,
        UserId currentUserId,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken)
    {
        var query = dbContext.AlertNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.OrganizationId == organizationId
                && (notification.RecipientUserId == null || notification.RecipientUserId == currentUserId));

        if (unreadOnly)
        {
            query = query.Where(notification => notification.Status == AlertNotificationStatuses.Unread);
        }

        var rows = await query.ToArrayAsync(cancellationToken);
        return rows
            .OrderByDescending(notification => notification.CreatedAt)
            .Take(limit)
            .ToArray();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
