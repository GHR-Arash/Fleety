namespace Fleety.Application.Fleet;

public sealed record VehicleGroupDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string? Description,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
