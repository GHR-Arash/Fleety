using Fleety.Application.Common;
using Fleety.Application.Maintenance;

namespace Fleety.Web.Api;

public static class MaintenanceRecordsEndpoint
{
    public static IEndpointRouteBuilder MapMaintenanceRecordsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/maintenance-records")
            .RequireAuthorization();

        group.MapGet("/", async (
            MaintenanceRecordService maintenanceRecords,
            CancellationToken cancellationToken) =>
        {
            var results = await maintenanceRecords.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{maintenanceRecordId:guid}", async (
            Guid maintenanceRecordId,
            MaintenanceRecordService maintenanceRecords,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenanceRecords.GetAsync(maintenanceRecordId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateMaintenanceRecordRequest request,
            MaintenanceRecordService maintenanceRecords,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenanceRecords.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPost("/generate-due", async (
            MaintenanceDueGenerationService dueGeneration,
            CancellationToken cancellationToken) =>
        {
            var result = await dueGeneration.GenerateDueAsync(DateTimeOffset.UtcNow, cancellationToken);
            return Results.Ok(result);
        });

        group.MapPost("/{maintenanceRecordId:guid}/complete", async (
            Guid maintenanceRecordId,
            CompleteMaintenanceRecordBody body,
            MaintenanceRecordService maintenanceRecords,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenanceRecords.CompleteAsync(
                new CompleteMaintenanceRecordRequest(
                    maintenanceRecordId,
                    body.CompletedAt,
                    body.CompletedOdometerMeters,
                    body.CompletedEngineHours,
                    body.CostAmount,
                    body.Notes),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPost("/{maintenanceRecordId:guid}/cancel", async (
            Guid maintenanceRecordId,
            CancelMaintenanceRecordBody body,
            MaintenanceRecordService maintenanceRecords,
            CancellationToken cancellationToken) =>
        {
            var result = await maintenanceRecords.CancelAsync(
                new CancelMaintenanceRecordRequest(maintenanceRecordId, body.Notes),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<MaintenanceRecordDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/maintenance-records/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "validation_error" => Results.BadRequest(result.Error),
            "conflict" => Results.Conflict(result.Error),
            "forbidden" => Results.StatusCode(StatusCodes.Status403Forbidden),
            "not_found" => Results.NotFound(result.Error),
            _ => Results.Problem(result.Error?.Message)
        };
    }

    public sealed record CompleteMaintenanceRecordBody(
        DateTimeOffset CompletedAt,
        decimal? CompletedOdometerMeters,
        decimal? CompletedEngineHours,
        decimal? CostAmount,
        string? Notes);

    public sealed record CancelMaintenanceRecordBody(string? Notes);
}
