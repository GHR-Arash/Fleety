namespace Fleety.Application.Fleet;

public sealed record DriverDto(
    Guid Id,
    Guid OrganizationId,
    string DisplayName,
    string? Email,
    string? PhoneNumber,
    string? LicenseNumber,
    DateOnly? LicenseExpiresOn,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ArchivedAt);
