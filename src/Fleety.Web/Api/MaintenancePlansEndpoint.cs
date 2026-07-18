using Fleety.Application.Common;
using Fleety.Application.Maintenance;

namespace Fleety.Web.Api;

public static class MaintenancePlansEndpoint
{
    public static IEndpointRouteBuilder MapMaintenancePlansEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/maintenance-plans")
            .RequireAuthorization();

        group.MapGet("/", async (
            MaintenancePlanService maintenancePlans,
            CancellationToken cancellationToken) =>
        {
            var results = await maintenancePlans.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{maintenancePlanId:guid}", async (
            Guid maintenancePlanId,
            MaintenancePlanService maintenancePlans,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenancePlans.GetAsync(maintenancePlanId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateMaintenancePlanRequest request,
            MaintenancePlanService maintenancePlans,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenancePlans.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPatch("/{maintenancePlanId:guid}", async (
            Guid maintenancePlanId,
            UpdateMaintenancePlanBody body,
            MaintenancePlanService maintenancePlans,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenancePlans.UpdateAsync(
                new UpdateMaintenancePlanRequest(
                    maintenancePlanId,
                    body.Name,
                    body.Description,
                    body.IntervalDays,
                    body.IntervalOdometerMeters,
                    body.IntervalEngineHours,
                    body.VehicleGroupIds),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPatch("/{maintenancePlanId:guid}/status", async (
            Guid maintenancePlanId,
            ChangeMaintenancePlanStatusBody body,
            MaintenancePlanService maintenancePlans,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenancePlans.ChangeStatusAsync(
                new ChangeMaintenancePlanStatusRequest(maintenancePlanId, body.Status),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<MaintenancePlanDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/maintenance-plans/{result.Value.Id}", result.Value)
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

    public sealed record UpdateMaintenancePlanBody(
        string Name,
        string? Description,
        int? IntervalDays,
        decimal? IntervalOdometerMeters,
        decimal? IntervalEngineHours,
        IReadOnlyCollection<Guid> VehicleGroupIds);

    public sealed record ChangeMaintenancePlanStatusBody(string Status);
}
