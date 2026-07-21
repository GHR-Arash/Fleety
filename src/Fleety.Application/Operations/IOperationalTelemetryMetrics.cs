namespace Fleety.Application.Operations;

public interface IOperationalTelemetryMetrics
{
    /// <summary>
    /// Records the final HTTP telemetry ingestion outcome seen by the web boundary.
    /// </summary>
    void RecordHttpTelemetryIngestion(TelemetryIngestionOutcomeSample sample);

    /// <summary>
    /// Records telemetry that reached live tracking publication.
    /// </summary>
    void RecordLiveTelemetryPublished(TelemetryLatencySample sample);

    /// <summary>
    /// Records a telemetry processing stage failure after telemetry persistence.
    /// </summary>
    void RecordTelemetryProcessingFailure(TelemetryProcessingFailureSample sample);

    /// <summary>
    /// Returns the current in-memory HTTP telemetry ingestion outcome snapshot.
    /// </summary>
    TelemetryIngestionOutcomeSnapshot GetIngestionSnapshot();

    /// <summary>
    /// Returns the current in-memory telemetry processing failure snapshot.
    /// </summary>
    TelemetryProcessingFailureSnapshot GetProcessingFailureSnapshot();

    /// <summary>
    /// Returns the current in-memory telemetry latency snapshot.
    /// </summary>
    TelemetryLatencySnapshot GetSnapshot();
}

public sealed record TelemetryIngestionOutcomeSample(
    string Status,
    DateTimeOffset OccurredAt);

public sealed record TelemetryProcessingFailureSample(
    string Stage,
    string ExceptionType,
    string Message,
    DateTimeOffset OccurredAt);

public sealed record TelemetryIngestionOutcomeSnapshot(
    long TotalCount,
    long AcceptedCount,
    long BadRequestCount,
    long UnauthorizedCount,
    long ForbiddenCount,
    long ConflictCount,
    long UnprocessableCount,
    long RateLimitedCount,
    long ProblemCount,
    string? LastStatus,
    DateTimeOffset? LastOccurredAt)
{
    public static TelemetryIngestionOutcomeSnapshot Empty { get; } = new(
        0,
        AcceptedCount: 0,
        BadRequestCount: 0,
        UnauthorizedCount: 0,
        ForbiddenCount: 0,
        ConflictCount: 0,
        UnprocessableCount: 0,
        RateLimitedCount: 0,
        ProblemCount: 0,
        LastStatus: null,
        LastOccurredAt: null);
}

public sealed record TelemetryProcessingFailureSnapshot(
    long TotalFailureCount,
    IReadOnlyCollection<TelemetryProcessingFailureStageSnapshot> Stages,
    string? LastStage,
    string? LastExceptionType,
    string? LastMessage,
    DateTimeOffset? LastOccurredAt)
{
    public static TelemetryProcessingFailureSnapshot Empty { get; } = new(
        0,
        Stages: [],
        LastStage: null,
        LastExceptionType: null,
        LastMessage: null,
        LastOccurredAt: null);
}

public sealed record TelemetryProcessingFailureStageSnapshot(
    string Stage,
    long Count);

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
