using Fleety.Domain.Identity;

namespace Fleety.Domain.Fleet;

public sealed class TrackingDevice
{
    public const int ExternalDeviceIdMaxLength = 120;
    public const int ProtocolMaxLength = 80;
    public const int SecretHashMaxLength = 512;

    private TrackingDevice()
    {
    }

    public TrackingDevice(
        TrackingDeviceId id,
        OrganizationId organizationId,
        string externalDeviceId,
        string protocol,
        string secretHash)
    {
        Id = id;
        OrganizationId = organizationId;
        Status = TrackingDeviceStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateDetails(externalDeviceId, protocol);
        ReplaceSecretHash(secretHash);

        UpdatedAt = CreatedAt;
    }

    public TrackingDeviceId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string ExternalDeviceId { get; private set; } = string.Empty;

    public string Protocol { get; private set; } = string.Empty;

    public string SecretHash { get; private set; } = string.Empty;

    public string Status { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? LastSeenAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == TrackingDeviceStatuses.Archived;

    public void UpdateDetails(string externalDeviceId, string protocol)
    {
        EnsureNotArchived();

        ExternalDeviceId = TrimRequired(
            externalDeviceId,
            ExternalDeviceIdMaxLength,
            nameof(externalDeviceId));
        Protocol = TrimRequired(protocol, ProtocolMaxLength, nameof(protocol));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReplaceSecretHash(string secretHash)
    {
        EnsureNotArchived();

        SecretHash = TrimRequired(secretHash, SecretHashMaxLength, nameof(secretHash));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkSeen(DateTimeOffset seenAt)
    {
        EnsureNotArchived();

        LastSeenAt = seenAt;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        EnsureNotArchived();
        Status = TrackingDeviceStatuses.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        EnsureNotArchived();
        Status = TrackingDeviceStatuses.Inactive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = TrackingDeviceStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private void EnsureNotArchived()
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived tracking devices cannot be changed.");
        }
    }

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
