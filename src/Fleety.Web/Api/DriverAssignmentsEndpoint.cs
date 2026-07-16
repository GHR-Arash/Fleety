using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class DriverAssignmentsEndpoint
{
    public static IEndpointRouteBuilder MapDriverAssignmentsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api")
            .RequireAuthorization();

        group.MapPost("/driver-assignments", async (
            CreateDriverAssignmentRequest request,
            DriverAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.AssignAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPatch("/driver-assignments/{assignmentId:guid}/end", async (
            Guid assignmentId,
            DriverAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.EndAsync(assignmentId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapGet("/drivers/{driverId:guid}/assignments", async (
            Guid driverId,
            DriverAssignmentService assignments,
            CancellationToken cancellationToken) =>
        {
            var result = await assignments.ListByDriverAsync(driverId, cancellationToken);
            return ToHttpResult(result);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<DriverAssignmentDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/driver-assignments/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return ToFailureResult(result.Error);
    }

    private static IResult ToHttpResult(
        ApplicationResult<IReadOnlyCollection<DriverAssignmentDto>> result)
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
