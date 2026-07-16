using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class VehiclesEndpoint
{
    public static IEndpointRouteBuilder MapVehiclesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/vehicles")
            .RequireAuthorization();

        group.MapGet("/", async (
            VehicleService vehicles,
            CancellationToken cancellationToken) =>
        {
            var results = await vehicles.ListActiveAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{vehicleId:guid}", async (
            Guid vehicleId,
            VehicleService vehicles,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicles.GetAsync(vehicleId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateVehicleRequest request,
            VehicleService vehicles,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicles.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPut("/{vehicleId:guid}", async (
            Guid vehicleId,
            UpdateVehicleBody body,
            VehicleService vehicles,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicles.UpdateAsync(
                new UpdateVehicleRequest(
                    vehicleId,
                    body.VehicleGroupId,
                    body.PlateNumber,
                    body.Vin,
                    body.Manufacturer,
                    body.Model,
                    body.ProductionYear,
                    body.Type,
                    body.FuelType,
                    body.Odometer,
                    body.EngineHours,
                    body.Capacity),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapDelete("/{vehicleId:guid}", async (
            Guid vehicleId,
            VehicleService vehicles,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicles.ArchiveAsync(vehicleId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<VehicleDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/vehicles/{result.Value.Id}", result.Value)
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

    public sealed record UpdateVehicleBody(
        Guid VehicleGroupId,
        string PlateNumber,
        string? Vin,
        string? Manufacturer,
        string? Model,
        int? ProductionYear,
        string? Type,
        string? FuelType,
        decimal? Odometer,
        decimal? EngineHours,
        int? Capacity);
}
