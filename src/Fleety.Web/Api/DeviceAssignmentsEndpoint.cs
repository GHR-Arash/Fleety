using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class DeviceAssignmentsEndpoint
{
    public static IEndpointRouteBuilder MapDeviceAssignmentsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/vehicles")
            .RequireAuthorization();

        group.MapPost("/{vehicleId:guid}/device-assignment", async (
            Guid vehicleId,
            CreateDeviceAssignmentRequest request,
            DeviceAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.AssignAsync(vehicleId, request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapDelete("/{vehicleId:guid}/device-assignment", async (
            Guid vehicleId,
            DeviceAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.EndActiveForVehicleAsync(vehicleId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapGet("/{vehicleId:guid}/device-assignments", async (
            Guid vehicleId,
            DeviceAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.ListByVehicleAsync(vehicleId, cancellationToken);
            return ToHttpResult(result);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<DeviceAssignmentDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/vehicles/{result.Value.VehicleId}/device-assignments/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return ToFailureResult(result.Error);
    }

    private static IResult ToHttpResult(
        ApplicationResult<IReadOnlyCollection<DeviceAssignmentDto>> result)
    {
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToFailureResult(result.Error);
    }

    private static IResult ToFailureResult(ApplicationError? error) =>
        error?.Code switch
        {
            "validation_error" => Results.BadRequest(error),
            "conflict" => Results.Conflict(error),
            "not_found" => Results.NotFound(error),
            _ => Results.Problem(error?.Message)
        };
}
