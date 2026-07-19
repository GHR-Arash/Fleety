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

        return endpoints;
    }
}
