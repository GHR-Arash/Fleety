using Fleety.Application.Operations;
using Fleety.Ingestion.Contracts;
using Fleety.Ingestion.Http;
using Fleety.Web.Operations;
using System.Text.Json;

namespace Fleety.Web.Api;

public static class HttpTelemetryIngestionEndpoint
{
    public static IEndpointRouteBuilder MapHttpTelemetryIngestionEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            async (
                HttpRequest httpRequest,
                HttpTelemetryIngestionService ingestion,
                IOperationalTelemetryMetrics metrics,
                InMemoryTelemetryIngestionRateLimiter rateLimiter,
                CancellationToken cancellationToken) =>
            {
                var rateLimitLease = rateLimiter.TryAcquire(httpRequest.HttpContext);
                if (!rateLimitLease.IsAllowed)
                {
                    if (rateLimitLease.RetryAfterSeconds is { } retryAfterSeconds)
                    {
                        httpRequest.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                    }

                    RecordOutcome(metrics, "RateLimited");
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);
                }

                var authorization = httpRequest.Headers.Authorization.ToString();
                if (string.IsNullOrWhiteSpace(authorization))
                {
                    RecordOutcome(metrics, TelemetryIngestionStatus.Unauthorized.ToString());
                    return Results.Unauthorized();
                }

                HttpTelemetryRequest? request;
                try
                {
                    request = await httpRequest.ReadFromJsonAsync<HttpTelemetryRequest>(
                        cancellationToken: cancellationToken);
                }
                catch (JsonException)
                {
                    RecordOutcome(metrics, TelemetryIngestionStatus.BadRequest.ToString());
                    return Results.BadRequest(new { error = "Telemetry payload is invalid JSON." });
                }
                catch (BadHttpRequestException)
                {
                    RecordOutcome(metrics, TelemetryIngestionStatus.BadRequest.ToString());
                    return Results.BadRequest(new { error = "Telemetry payload must be JSON." });
                }

                if (request is null)
                {
                    RecordOutcome(metrics, TelemetryIngestionStatus.BadRequest.ToString());
                    return Results.BadRequest(new { error = "Telemetry payload is required." });
                }

                var idempotencyKey = httpRequest.Headers[
                    TelemetryIngestionDefaults.IdempotencyKeyHeaderName].ToString();

                TelemetryIngestionResult result;
                try
                {
                    result = await ingestion.IngestAsync(
                        request,
                        authorization,
                        idempotencyKey,
                        cancellationToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    RecordOutcome(metrics, "Problem");
                    return Results.Problem(
                        title: "Telemetry processing failed.",
                        detail: "Telemetry was accepted by the endpoint but failed during processing.",
                        statusCode: StatusCodes.Status500InternalServerError);
                }

                RecordOutcome(metrics, result.Status.ToString());
                return ToHttpResult(result);
            }).DisableAntiforgery();

        return endpoints;
    }

    private static IResult ToHttpResult(TelemetryIngestionResult result)
    {
        return result.Status switch
        {
            TelemetryIngestionStatus.Accepted => Results.Accepted(),
            TelemetryIngestionStatus.BadRequest => Results.BadRequest(new { error = result.Message }),
            TelemetryIngestionStatus.Unauthorized => Results.Unauthorized(),
            TelemetryIngestionStatus.Forbidden => Results.Json(new { error = result.Message }, statusCode: StatusCodes.Status403Forbidden),
            TelemetryIngestionStatus.Conflict => Results.Conflict(new { error = result.Message }),
            TelemetryIngestionStatus.Unprocessable => Results.UnprocessableEntity(new { error = result.Message }),
            _ => Results.Problem(result.Message)
        };
    }

    private static void RecordOutcome(IOperationalTelemetryMetrics metrics, string status)
    {
        metrics.RecordHttpTelemetryIngestion(new TelemetryIngestionOutcomeSample(status, DateTimeOffset.UtcNow));
    }
}
