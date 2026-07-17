using Fleety.Application.Alerts;
using Fleety.Application.Common;

namespace Fleety.Web.Api;

public static class AlertRulesEndpoint
{
    public static IEndpointRouteBuilder MapAlertRulesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/alert-rules")
            .RequireAuthorization();

        group.MapGet("/", async (
            AlertRuleService alertRules,
            CancellationToken cancellationToken) =>
        {
            var results = await alertRules.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{alertRuleId:guid}", async (
            Guid alertRuleId,
            AlertRuleService alertRules,
            CancellationToken cancellationToken) =>
        {
            var result = await alertRules.GetAsync(alertRuleId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateAlertRuleRequest request,
            AlertRuleService alertRules,
            CancellationToken cancellationToken) =>
        {
            var result = await alertRules.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPatch("/{alertRuleId:guid}", async (
            Guid alertRuleId,
            UpdateAlertRuleBody body,
            AlertRuleService alertRules,
            CancellationToken cancellationToken) =>
        {
            var result = await alertRules.UpdateAsync(
                new UpdateAlertRuleRequest(
                    alertRuleId,
                    body.Name,
                    body.RuleType,
                    body.Severity,
                    body.GeofenceEventMode,
                    body.SpeedThresholdKph,
                    body.IdleThresholdSeconds,
                    body.OfflineThresholdSeconds,
                    body.SuppressionWindowSeconds,
                    body.VehicleGroupIds),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPatch("/{alertRuleId:guid}/status", async (
            Guid alertRuleId,
            ChangeAlertRuleStatusBody body,
            AlertRuleService alertRules,
            CancellationToken cancellationToken) =>
        {
            var result = await alertRules.ChangeStatusAsync(
                new ChangeAlertRuleStatusRequest(alertRuleId, body.Status),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<AlertRuleDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/alert-rules/{result.Value.Id}", result.Value)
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

    public sealed record UpdateAlertRuleBody(
        string Name,
        string RuleType,
        string Severity,
        string GeofenceEventMode,
        double? SpeedThresholdKph,
        int? IdleThresholdSeconds,
        int? OfflineThresholdSeconds,
        int SuppressionWindowSeconds,
        IReadOnlyCollection<Guid> VehicleGroupIds);

    public sealed record ChangeAlertRuleStatusBody(string Status);
}
