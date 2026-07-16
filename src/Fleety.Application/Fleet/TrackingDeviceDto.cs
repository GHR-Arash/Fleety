namespace Fleety.Application.Fleet;

public sealed record TrackingDeviceDto(
    Guid Id,
    Guid OrganizationId,
    string ExternalDeviceId,
    string Protocol,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastSeenAt,
    DateTimeOffset? ArchivedAt);
