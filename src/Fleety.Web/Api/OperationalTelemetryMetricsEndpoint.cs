using Fleety.Application.Operations;

namespace Fleety.Web.Api;

public static class OperationalTelemetryMetricsEndpoint
{
    public static IEndpointRouteBuilder MapOperationalTelemetryMetricsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/operations/telemetry-latency", (
            IOperationalTelemetryMetrics metrics) =>
                Results.Ok(metrics.GetSnapshot()))
            .RequireAuthorization();

        endpoints.MapGet("/api/operations/telemetry-ingestion", (
            IOperationalTelemetryMetrics metrics) =>
                Results.Ok(metrics.GetIngestionSnapshot()))
            .RequireAuthorization();

        endpoints.MapGet("/api/operations/telemetry-processing", (
            IOperationalTelemetryMetrics metrics) =>
                Results.Ok(metrics.GetProcessingFailureSnapshot()))
            .RequireAuthorization();

        return endpoints;
    }
}
