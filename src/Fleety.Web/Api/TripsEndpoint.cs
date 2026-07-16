using System.Text;
using Fleety.Application.Common;
using Fleety.Application.Trips;

namespace Fleety.Web.Api;

public static class TripsEndpoint
{
    public static IEndpointRouteBuilder MapTripsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/trips")
            .RequireAuthorization();

        group.MapGet("/", async (
            Guid? vehicleId,
            Guid? driverId,
            Guid? vehicleGroupId,
            string? status,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            TripHistoryService tripHistory,
            CancellationToken cancellationToken) =>
        {
            var results = await tripHistory.ListAsync(
                new TripHistoryListRequest(vehicleId, driverId, vehicleGroupId, status, from, to, limit),
                cancellationToken);

            return Results.Ok(results);
        });

        group.MapGet("/export.csv", async (
            Guid? vehicleId,
            Guid? driverId,
            Guid? vehicleGroupId,
            string? status,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            TripCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportAsync(
                new TripHistoryListRequest(vehicleId, driverId, vehicleGroupId, status, from, to, limit),
                cancellationToken);

            return Results.File(
                Encoding.UTF8.GetBytes(result.Content),
                TripCsvExportService.ContentType,
                result.FileName);
        });

        group.MapGet("/{tripId:guid}", async (
            Guid tripId,
            TripHistoryService tripHistory,
            CancellationToken cancellationToken) =>
        {
            var result = await tripHistory.GetAsync(tripId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapGet("/{tripId:guid}/route", async (
            Guid tripId,
            TripHistoryService tripHistory,
            CancellationToken cancellationToken) =>
        {
            var result = await tripHistory.ListRouteAsync(tripId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{tripId:guid}/recalculate", async (
            Guid tripId,
            TripRecalculationService recalculation,
            CancellationToken cancellationToken) =>
        {
            var result = await recalculation.RecalculateAsync(tripId, cancellationToken);
            return ToHttpResult(result);
        });

        return endpoints;
    }

    private static IResult ToHttpResult<T>(ApplicationResult<T> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "not_found" => Results.NotFound(result.Error),
            _ => Results.Problem(result.Error?.Message)
        };
    }
}
