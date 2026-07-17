using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Alerts;

namespace Fleety.Application.Alerts;

public sealed class AlertNotificationService(
    ICurrentOrganizationContext currentOrganization,
    IAlertNotificationRepository notifications)
{
    public async Task<IReadOnlyCollection<AlertNotificationDto>> ListAsync(
        bool unreadOnly = false,
        int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await notifications.ListAsync(
            currentOrganization.OrganizationId,
            currentOrganization.UserId,
            unreadOnly,
            Math.Clamp(limit ?? 20, 1, 100),
            cancellationToken);

        return rows.Select(ToDto).ToArray();
    }

    /// <summary>Marks an authorized in-app notification as read.</summary>
    public async Task<ApplicationResult<AlertNotificationDto>> MarkReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await notifications.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertNotificationId(notificationId),
            cancellationToken);
        if (notification is null || !CanRead(notification))
        {
            return ApplicationResult<AlertNotificationDto>.Failure(
                ApplicationError.NotFound("Alert notification was not found."));
        }

        var previousStatus = notification.Status;
        notification.MarkRead(DateTimeOffset.UtcNow);
        if (notification.Status != previousStatus)
        {
            await notifications.SaveChangesAsync(cancellationToken);
        }

        return ApplicationResult<AlertNotificationDto>.Success(ToDto(notification));
    }

    private bool CanRead(AlertNotification notification) =>
        notification.RecipientUserId is null
        || notification.RecipientUserId == currentOrganization.UserId;

    private static AlertNotificationDto ToDto(AlertNotification notification) =>
        new(
            notification.Id.Value,
            notification.AlertId.Value,
            notification.RecipientUserId?.Value,
            notification.Title,
            notification.Body,
            notification.Status,
            notification.CreatedAt,
            notification.ReadAt);
}
