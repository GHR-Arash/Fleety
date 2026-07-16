namespace Fleety.Processing.Geofences;

public sealed class GeofenceProcessingOptions
{
    public int TransitionDebounceSeconds { get; init; } = 60;

    public TimeSpan TransitionDebounceWindow =>
        TimeSpan.FromSeconds(Math.Max(0, TransitionDebounceSeconds));
}
