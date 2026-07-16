namespace Fleety.Application.Fleet;

public sealed record TrackingDeviceSecretDto(TrackingDeviceDto Device, string PlaintextSecret);
