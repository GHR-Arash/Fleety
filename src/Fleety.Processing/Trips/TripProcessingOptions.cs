namespace Fleety.Processing.Trips;

public sealed class TripProcessingOptions
{
    public double MovementSpeedThresholdKph { get; init; } = 5;

    public TimeSpan StopDuration { get; init; } = TimeSpan.FromMinutes(5);

    public TimeSpan MinimumTripDuration { get; init; } = TimeSpan.Zero;

    public double MinimumTripDistanceMeters { get; init; }
}
