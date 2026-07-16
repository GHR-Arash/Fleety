using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class VehicleGroupsEndpoint
{
    public static IEndpointRouteBuilder MapVehicleGroupsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/vehicle-groups")
            .RequireAuthorization();

        group.MapGet("/", async (
            VehicleGroupService vehicleGroups,
            CancellationToken cancellationToken) =>
        {
            var results = await vehicleGroups.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapPost("/", async (
            CreateVehicleGroupRequest request,
            VehicleGroupService vehicleGroups,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicleGroups.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPut("/{vehicleGroupId:guid}", async (
            Guid vehicleGroupId,
            UpdateVehicleGroupBody body,
            VehicleGroupService vehicleGroups,
            CancellationToken cancellationToken) =>
        {
            var result = await vehicleGroups.UpdateAsync(
                new UpdateVehicleGroupRequest(vehicleGroupId, body.Name, body.Description),
                cancellationToken);
            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<VehicleGroupDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/vehicle-groups/{result.Value.Id}", result.Value)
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

    public sealed record UpdateVehicleGroupBody(string Name, string? Description);
}
