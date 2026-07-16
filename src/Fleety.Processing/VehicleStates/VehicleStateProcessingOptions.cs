namespace Fleety.Processing.VehicleStates;

public sealed class VehicleStateProcessingOptions
{
    public double MovingSpeedThresholdKph { get; init; } = 5;

    public TimeSpan OfflineTimeout { get; init; } = TimeSpan.FromMinutes(5);
}
