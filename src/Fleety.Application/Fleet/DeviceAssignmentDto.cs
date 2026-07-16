namespace Fleety.Application.Fleet;

public sealed record DeviceAssignmentDto(
    Guid Id,
    Guid OrganizationId,
    Guid VehicleId,
    Guid TrackingDeviceId,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    Guid? CreatedByUserId);
