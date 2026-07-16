namespace Fleety.Application.Fleet;

public sealed record DriverAssignmentDto(
    Guid Id,
    Guid OrganizationId,
    Guid VehicleId,
    Guid DriverId,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    Guid? CreatedByUserId);
