using Fleety.Application.Common;
using Fleety.Application.Geofences;

namespace Fleety.Web.Api;

public static class GeofencesEndpoint
{
    public static IEndpointRouteBuilder MapGeofencesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/geofences")
            .RequireAuthorization();

        group.MapGet("/", async (
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var results = await geofences.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{geofenceId:guid}", async (
            Guid geofenceId,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.GetAsync(geofenceId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateGeofenceRequest request,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPost("/polygon", async (
            CreatePolygonGeofenceRequest request,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.CreatePolygonAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPatch("/{geofenceId:guid}", async (
            Guid geofenceId,
            UpdateGeofenceBody body,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.UpdateAsync(
                new UpdateGeofenceRequest(
                    geofenceId,
                    body.Name,
                    body.Category,
                    body.CenterLatitude,
                    body.CenterLongitude,
                    body.RadiusMeters,
                    body.VehicleGroupIds),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPatch("/{geofenceId:guid}/polygon", async (
            Guid geofenceId,
            UpdatePolygonGeofenceBody body,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.UpdatePolygonAsync(
                new UpdatePolygonGeofenceRequest(
                    geofenceId,
                    body.Name,
                    body.Category,
                    body.Vertices,
                    body.VehicleGroupIds),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPatch("/{geofenceId:guid}/status", async (
            Guid geofenceId,
            ChangeGeofenceStatusBody body,
            GeofenceService geofences,
            CancellationToken cancellationToken) =>
        {
            var result = await geofences.ChangeStatusAsync(
                new ChangeGeofenceStatusRequest(geofenceId, body.Status),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<GeofenceDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/geofences/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "validation_error" => Results.BadRequest(result.Error),
            "conflict" => Results.Conflict(result.Error),
            "not_found" => Results.NotFound(result.Error),
            _ => Results.Problem(result.Error?.Message)
        };
    }

    public sealed record UpdateGeofenceBody(
        string Name,
        string Category,
        double CenterLatitude,
        double CenterLongitude,
        double RadiusMeters,
        IReadOnlyCollection<Guid> VehicleGroupIds);

    public sealed record UpdatePolygonGeofenceBody(
        string Name,
        string Category,
        IReadOnlyCollection<GeofencePolygonVertexDto> Vertices,
        IReadOnlyCollection<Guid> VehicleGroupIds);

    public sealed record ChangeGeofenceStatusBody(string Status);
}
