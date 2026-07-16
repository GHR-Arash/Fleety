namespace Fleety.Application.Fleet;

public sealed record UpdateTrackingDeviceStatusRequest(Guid TrackingDeviceId, string Status);
