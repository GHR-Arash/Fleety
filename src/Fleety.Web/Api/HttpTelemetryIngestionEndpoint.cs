using Fleety.Ingestion.Contracts;
using Fleety.Ingestion.Http;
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
                CancellationToken cancellationToken) =>
            {
                var authorization = httpRequest.Headers.Authorization.ToString();
                if (string.IsNullOrWhiteSpace(authorization))
                {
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
                    return Results.BadRequest(new { error = "Telemetry payload is invalid JSON." });
                }
                catch (BadHttpRequestException)
                {
                    return Results.BadRequest(new { error = "Telemetry payload must be JSON." });
                }

                if (request is null)
                {
                    return Results.BadRequest(new { error = "Telemetry payload is required." });
                }

                var idempotencyKey = httpRequest.Headers[
                    TelemetryIngestionDefaults.IdempotencyKeyHeaderName].ToString();

                var result = await ingestion.IngestAsync(
                    request,
                    authorization,
                    idempotencyKey,
                    cancellationToken);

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
}
