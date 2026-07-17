namespace Fleety.Application.Alerts;

public sealed record AlertNotificationDto(
    Guid Id,
    Guid AlertId,
    Guid? RecipientUserId,
    string Title,
    string Body,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
