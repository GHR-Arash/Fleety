using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Web.Api;

public static class OperationalHealthEndpoint
{
    public static IEndpointRouteBuilder MapOperationalHealthEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", () =>
            Results.Ok(OperationalHealthResponse.Healthy("live", [])))
            .AllowAnonymous();

        endpoints.MapGet("/health/ready", async (
            IOperationalHealthProbe probe,
            CancellationToken cancellationToken) =>
        {
            var checks = await probe.CheckReadinessAsync(cancellationToken);
            var isHealthy = checks.All(check => check.Status == OperationalHealthStatuses.Healthy);
            var response = isHealthy
                ? OperationalHealthResponse.Healthy("ready", checks)
                : OperationalHealthResponse.Unhealthy("ready", checks);

            return Results.Json(
                response,
                statusCode: isHealthy
                    ? StatusCodes.Status200OK
                    : StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();

        return endpoints;
    }
}

public interface IOperationalHealthProbe
{
    /// <summary>
    /// Checks dependencies required before Fleety should receive traffic.
    /// </summary>
    Task<IReadOnlyCollection<OperationalHealthCheckDto>> CheckReadinessAsync(CancellationToken cancellationToken);
}

public sealed class EfOperationalHealthProbe(FleetyDbContext dbContext, ILogger<EfOperationalHealthProbe> logger)
    : IOperationalHealthProbe
{
    public async Task<IReadOnlyCollection<OperationalHealthCheckDto>> CheckReadinessAsync(
        CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            var duration = DateTimeOffset.UtcNow - startedAt;

            return
            [
                new OperationalHealthCheckDto(
                    "postgres",
                    canConnect ? OperationalHealthStatuses.Healthy : OperationalHealthStatuses.Unhealthy,
                    "PostgreSQL connection",
                    duration.TotalMilliseconds,
                    canConnect ? null : "Database connection failed.")
            ];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(
                exception,
                "Operational readiness check failed for dependency {DependencyName}.",
                "postgres");

            var duration = DateTimeOffset.UtcNow - startedAt;

            return
            [
                new OperationalHealthCheckDto(
                    "postgres",
                    OperationalHealthStatuses.Unhealthy,
                    "PostgreSQL connection",
                    duration.TotalMilliseconds,
                    exception.GetType().Name)
            ];
        }
    }
}

public static class OperationalHealthStatuses
{
    public const string Healthy = "Healthy";
    public const string Unhealthy = "Unhealthy";
}

public sealed record OperationalHealthResponse(
    string Status,
    string Mode,
    DateTimeOffset CheckedAt,
    IReadOnlyCollection<OperationalHealthCheckDto> Checks)
{
    public static OperationalHealthResponse Healthy(
        string mode,
        IReadOnlyCollection<OperationalHealthCheckDto> checks) =>
        new(OperationalHealthStatuses.Healthy, mode, DateTimeOffset.UtcNow, checks);

    public static OperationalHealthResponse Unhealthy(
        string mode,
        IReadOnlyCollection<OperationalHealthCheckDto> checks) =>
        new(OperationalHealthStatuses.Unhealthy, mode, DateTimeOffset.UtcNow, checks);
}

public sealed record OperationalHealthCheckDto(
    string Name,
    string Status,
    string Description,
    double DurationMilliseconds,
    string? Error);
