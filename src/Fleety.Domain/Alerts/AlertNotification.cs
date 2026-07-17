using Fleety.Domain.Identity;

namespace Fleety.Domain.Alerts;

public sealed class AlertNotification
{
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 500;
    public const int StatusMaxLength = 40;

    private AlertNotification()
    {
    }

    public AlertNotification(
        AlertNotificationId id,
        OrganizationId organizationId,
        AlertId alertId,
        UserId? recipientUserId,
        string title,
        string body,
        DateTimeOffset createdAt)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Alert notification ID cannot be empty.", nameof(id));
        }

        if (createdAt == default)
        {
            throw new ArgumentException("Notification creation timestamp is required.", nameof(createdAt));
        }

        Id = id;
        OrganizationId = organizationId;
        AlertId = alertId;
        RecipientUserId = recipientUserId;
        Title = TrimRequired(title, TitleMaxLength, nameof(title));
        Body = TrimRequired(body, BodyMaxLength, nameof(body));
        Status = AlertNotificationStatuses.Unread;
        CreatedAt = createdAt;
    }

    public AlertNotificationId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public AlertId AlertId { get; private set; }

    public UserId? RecipientUserId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Body { get; private set; } = string.Empty;

    public string Status { get; private set; } = AlertNotificationStatuses.Unread;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset readAt)
    {
        if (readAt == default)
        {
            throw new ArgumentException("Read timestamp is required.", nameof(readAt));
        }

        if (Status == AlertNotificationStatuses.Read)
        {
            return;
        }

        Status = AlertNotificationStatuses.Read;
        ReadAt = readAt;
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
    }
}
