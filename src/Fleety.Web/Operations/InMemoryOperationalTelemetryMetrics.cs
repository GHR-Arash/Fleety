using Fleety.Application.Operations;

namespace Fleety.Web.Operations;

public sealed class InMemoryOperationalTelemetryMetrics : IOperationalTelemetryMetrics
{
    private readonly object syncRoot = new();
    private readonly Dictionary<string, long> ingestionCounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> processingFailureCounts = new(StringComparer.OrdinalIgnoreCase);
    private long publishedTelemetryCount;
    private long totalIngestionCount;
    private long totalProcessingFailureCount;
    private double totalReceiveToPublishMilliseconds;
    private double maxReceiveToPublishMilliseconds;
    private TelemetryIngestionOutcomeSample? lastIngestionSample;
    private TelemetryProcessingFailureSample? lastProcessingFailureSample;
    private TelemetryLatencySample? lastSample;

    public void RecordHttpTelemetryIngestion(TelemetryIngestionOutcomeSample sample)
    {
        lock (syncRoot)
        {
            totalIngestionCount++;
            ingestionCounts[sample.Status] = ingestionCounts.GetValueOrDefault(sample.Status) + 1;
            lastIngestionSample = sample;
        }
    }

    public void RecordTelemetryProcessingFailure(TelemetryProcessingFailureSample sample)
    {
        lock (syncRoot)
        {
            totalProcessingFailureCount++;
            processingFailureCounts[sample.Stage] = processingFailureCounts.GetValueOrDefault(sample.Stage) + 1;
            lastProcessingFailureSample = sample;
        }
    }

    public void RecordLiveTelemetryPublished(TelemetryLatencySample sample)
    {
        var receiveToPublishMilliseconds = Math.Max(0, (sample.PublishedAt - sample.ReceivedAt).TotalMilliseconds);

        lock (syncRoot)
        {
            publishedTelemetryCount++;
            totalReceiveToPublishMilliseconds += receiveToPublishMilliseconds;
            maxReceiveToPublishMilliseconds = Math.Max(maxReceiveToPublishMilliseconds, receiveToPublishMilliseconds);
            lastSample = sample;
        }
    }

    public TelemetryIngestionOutcomeSnapshot GetIngestionSnapshot()
    {
        lock (syncRoot)
        {
            if (lastIngestionSample is null || totalIngestionCount == 0)
            {
                return TelemetryIngestionOutcomeSnapshot.Empty;
            }

            return new TelemetryIngestionOutcomeSnapshot(
                totalIngestionCount,
                GetIngestionCount("Accepted"),
                GetIngestionCount("BadRequest"),
                GetIngestionCount("Unauthorized"),
                GetIngestionCount("Forbidden"),
                GetIngestionCount("Conflict"),
                GetIngestionCount("Unprocessable"),
                GetIngestionCount("RateLimited"),
                GetIngestionCount("Problem"),
                lastIngestionSample.Status,
                lastIngestionSample.OccurredAt);
        }
    }

    public TelemetryProcessingFailureSnapshot GetProcessingFailureSnapshot()
    {
        lock (syncRoot)
        {
            if (lastProcessingFailureSample is null || totalProcessingFailureCount == 0)
            {
                return TelemetryProcessingFailureSnapshot.Empty;
            }

            var stages = processingFailureCounts
                .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .Select(pair => new TelemetryProcessingFailureStageSnapshot(pair.Key, pair.Value))
                .ToArray();

            return new TelemetryProcessingFailureSnapshot(
                totalProcessingFailureCount,
                stages,
                lastProcessingFailureSample.Stage,
                lastProcessingFailureSample.ExceptionType,
                lastProcessingFailureSample.Message,
                lastProcessingFailureSample.OccurredAt);
        }
    }

    public TelemetryLatencySnapshot GetSnapshot()
    {
        lock (syncRoot)
        {
            if (lastSample is null || publishedTelemetryCount == 0)
            {
                return TelemetryLatencySnapshot.Empty;
            }

            var receiveToPublishMilliseconds = Math.Max(
                0,
                (lastSample.PublishedAt - lastSample.ReceivedAt).TotalMilliseconds);
            var processingMilliseconds = Math.Max(
                0,
                (lastSample.ProcessedAt - lastSample.ReceivedAt).TotalMilliseconds);

            return new TelemetryLatencySnapshot(
                publishedTelemetryCount,
                lastSample.ReceivedAt,
                lastSample.ProcessedAt,
                lastSample.PublishedAt,
                receiveToPublishMilliseconds,
                processingMilliseconds,
                totalReceiveToPublishMilliseconds / publishedTelemetryCount,
                maxReceiveToPublishMilliseconds);
        }
    }

    private long GetIngestionCount(string status) =>
        ingestionCounts.GetValueOrDefault(status);
}
