namespace Fleety.Domain.Trips;

public readonly record struct TripId(Guid Value)
{
    public static TripId New() => new(Guid.NewGuid());
}
