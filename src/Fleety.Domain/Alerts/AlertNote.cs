using Fleety.Domain.Identity;

namespace Fleety.Domain.Alerts;

public sealed class AlertNote
{
    public const int BodyMaxLength = 1_000;

    private AlertNote()
    {
    }

    public AlertNote(
        AlertNoteId id,
        AlertId alertId,
        UserId authorUserId,
        string body,
        DateTimeOffset createdAt)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Alert note ID cannot be empty.", nameof(id));
        }

        if (alertId.Value == Guid.Empty)
        {
            throw new ArgumentException("Alert ID cannot be empty.", nameof(alertId));
        }

        if (createdAt == default)
        {
            throw new ArgumentException("Alert note creation timestamp is required.", nameof(createdAt));
        }

        Id = id;
        AlertId = alertId;
        AuthorUserId = authorUserId;
        Body = TrimRequired(body, BodyMaxLength, nameof(body));
        CreatedAt = createdAt;
    }

    public AlertNoteId Id { get; private set; }

    public AlertId AlertId { get; private set; }

    public UserId AuthorUserId { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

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
