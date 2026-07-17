using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertNotificationRepository
{
    Task AddAsync(AlertNotification notification, CancellationToken cancellationToken);

    Task<AlertNotification?> GetByIdAsync(
        OrganizationId organizationId,
        AlertNotificationId notificationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AlertNotification>> ListAsync(
        OrganizationId organizationId,
        UserId currentUserId,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
