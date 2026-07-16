namespace Fleety.Domain.Trips;

public readonly record struct TripRoutePointId(Guid Value)
{
    public static TripRoutePointId New() => new(Guid.NewGuid());
}
