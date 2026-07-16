namespace Fleety.Ingestion.Http;

public sealed class TelemetryValidationOptions
{
    public TimeSpan FutureTimestampTolerance { get; init; } = TimeSpan.FromMinutes(5);
}
