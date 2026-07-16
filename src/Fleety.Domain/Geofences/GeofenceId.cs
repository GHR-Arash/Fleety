namespace Fleety.Domain.Geofences;

public readonly record struct GeofenceId(Guid Value)
{
    public static GeofenceId New() => new(Guid.NewGuid());
}
