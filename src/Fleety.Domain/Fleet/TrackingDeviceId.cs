namespace Fleety.Domain.Fleet;

public readonly record struct TrackingDeviceId(Guid Value)
{
    public static TrackingDeviceId New() => new(Guid.NewGuid());
}
