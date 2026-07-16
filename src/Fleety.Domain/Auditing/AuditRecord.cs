using Fleety.Domain.Identity;

namespace Fleety.Domain.Auditing;

public sealed class AuditRecord
{
    public const int ActionMaxLength = 120;
    public const int TargetTypeMaxLength = 80;
    public const int TargetIdMaxLength = 80;

    private AuditRecord()
    {
    }

    public AuditRecord(
        AuditRecordId id,
        OrganizationId organizationId,
        UserId? actorUserId,
        string action,
        string targetType,
        string targetId,
        DateTimeOffset occurredAt,
        string metadataJson)
    {
        if (occurredAt == default)
        {
            throw new ArgumentException("Audit occurrence time is required.", nameof(occurredAt));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(metadataJson);

        Id = id;
        OrganizationId = organizationId;
        ActorUserId = actorUserId;
        Action = TrimRequired(action, ActionMaxLength, nameof(action));
        TargetType = TrimRequired(targetType, TargetTypeMaxLength, nameof(targetType));
        TargetId = TrimRequired(targetId, TargetIdMaxLength, nameof(targetId));
        OccurredAt = occurredAt;
        MetadataJson = metadataJson.Trim();
    }

    public AuditRecordId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public UserId? ActorUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string TargetType { get; private set; } = string.Empty;

    public string TargetId { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public string MetadataJson { get; private set; } = "{}";

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }
}
