using Fleety.Application.Common;
using Fleety.Application.LiveTracking;

namespace Fleety.Web.Api;

public static class LiveTrackingEndpoint
{
    public static IEndpointRouteBuilder MapLiveTrackingEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/live")
            .RequireAuthorization();

        group.MapGet("/vehicles", async (
            string? status,
            Guid? vehicleGroupId,
            string? search,
            int? limit,
            LiveTrackingService liveTracking,
            CancellationToken cancellationToken) =>
        {
            var results = await liveTracking.ListVehiclesAsync(
                new LiveTrackingListRequest(status, vehicleGroupId, search, limit),
                cancellationToken);

            return Results.Ok(results);
        });

        group.MapGet("/vehicles/{vehicleId:guid}", async (
            Guid vehicleId,
            LiveTrackingService liveTracking,
            CancellationToken cancellationToken) =>
        {
            var result = await liveTracking.GetVehicleAsync(vehicleId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapGet("/vehicles/{vehicleId:guid}/trail", async (
            Guid vehicleId,
            int? limit,
            DateTimeOffset? since,
            LiveTrackingService liveTracking,
            CancellationToken cancellationToken) =>
        {
            var result = await liveTracking.ListTrailAsync(
                vehicleId,
                new LiveTrackingTrailRequest(limit, since),
                cancellationToken);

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
