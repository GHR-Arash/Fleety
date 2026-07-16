namespace Fleety.Domain.Geofences;

public readonly record struct GeofenceEventId(Guid Value)
{
    public static GeofenceEventId New() => new(Guid.NewGuid());
}
