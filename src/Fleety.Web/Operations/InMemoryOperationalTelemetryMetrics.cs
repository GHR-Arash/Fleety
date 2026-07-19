using Fleety.Application.Operations;

namespace Fleety.Web.Operations;

public sealed class InMemoryOperationalTelemetryMetrics : IOperationalTelemetryMetrics
{
    private readonly object syncRoot = new();
    private long publishedTelemetryCount;
    private double totalReceiveToPublishMilliseconds;
    private double maxReceiveToPublishMilliseconds;
    private TelemetryLatencySample? lastSample;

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
}
