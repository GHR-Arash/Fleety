using Fleety.Application.Alerts;
using Fleety.Application.Common;

namespace Fleety.Web.Api;

public static class AlertsEndpoint
{
    public static IEndpointRouteBuilder MapAlertsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/alerts")
            .RequireAuthorization();

        group.MapGet("/", async (
            string? status,
            Guid? vehicleGroupId,
            Guid? vehicleId,
            string? sourceType,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            AlertListService alerts,
            CancellationToken cancellationToken) =>
        {
            var results = await alerts.ListAsync(
                new AlertListRequest(status, vehicleGroupId, vehicleId, sourceType, from, to, limit),
                cancellationToken);

            return Results.Ok(results);
        });

        group.MapPost("/{alertId:guid}/acknowledge", async (
            Guid alertId,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.AcknowledgeAsync(alertId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/resolve", async (
            Guid alertId,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.ResolveAsync(alertId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/assign-to-me", async (
            Guid alertId,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.AssignToMeAsync(alertId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/assign", async (
            Guid alertId,
            AssignAlertBody body,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.AssignAsync(alertId, body.UserId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/unassign", async (
            Guid alertId,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.UnassignAsync(alertId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/notes", async (
            Guid alertId,
            AddAlertNoteBody body,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.AddNoteAsync(alertId, body.Body, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/{alertId:guid}/escalate", async (
            Guid alertId,
            AlertActionService alerts,
            CancellationToken cancellationToken) =>
        {
            var result = await alerts.EscalateAsync(alertId, cancellationToken);
            return ToHttpResult(result);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(ApplicationResult<AlertDto> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "validation_error" => Results.BadRequest(result.Error),
            "conflict" => Results.Conflict(result.Error),
            "not_found" => Results.NotFound(result.Error),
            _ => Results.Problem(result.Error?.Message)
        };
    }

    public sealed record AddAlertNoteBody(string Body);

    public sealed record AssignAlertBody(Guid UserId);
}
