namespace Fleety.Application.Operations;

public interface IOperationalTelemetryMetrics
{
    /// <summary>
    /// Records telemetry that reached live tracking publication.
    /// </summary>
    void RecordLiveTelemetryPublished(TelemetryLatencySample sample);

    /// <summary>
    /// Returns the current in-memory telemetry latency snapshot.
    /// </summary>
    TelemetryLatencySnapshot GetSnapshot();
}

public sealed record TelemetryLatencySample(
    DateTimeOffset ReceivedAt,
    DateTimeOffset ProcessedAt,
    DateTimeOffset PublishedAt);

public sealed record TelemetryLatencySnapshot(
    long PublishedTelemetryCount,
    DateTimeOffset? LastReceivedAt,
    DateTimeOffset? LastProcessedAt,
    DateTimeOffset? LastPublishedAt,
    double? LastReceiveToPublishMilliseconds,
    double? LastProcessingMilliseconds,
    double? AverageReceiveToPublishMilliseconds,
    double? MaxReceiveToPublishMilliseconds)
{
    public static TelemetryLatencySnapshot Empty { get; } = new(
        0,
        LastReceivedAt: null,
        LastProcessedAt: null,
        LastPublishedAt: null,
        LastReceiveToPublishMilliseconds: null,
        LastProcessingMilliseconds: null,
        AverageReceiveToPublishMilliseconds: null,
        MaxReceiveToPublishMilliseconds: null);
}
