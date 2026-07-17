using Fleety.Domain.Alerts;

namespace Fleety.Application.Alerts;

public sealed class AlertNotificationWriter(IAlertNotificationRepository notifications)
    : IAlertNotificationWriter
{
    /// <summary>Creates the initial in-app notification for a newly persisted alert.</summary>
    public Task NotifyAlertCreatedAsync(Alert alert, CancellationToken cancellationToken)
    {
        var notification = new AlertNotification(
            AlertNotificationId.New(),
            alert.OrganizationId,
            alert.Id,
            recipientUserId: null,
            alert.Title,
            $"{alert.Severity} alert from {alert.SourceType}",
            DateTimeOffset.UtcNow);

        return notifications.AddAsync(notification, cancellationToken);
    }
}
