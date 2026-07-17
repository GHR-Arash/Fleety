using Fleety.Application.Alerts;
using Fleety.Application.Common;

namespace Fleety.Web.Api;

public static class AlertNotificationsEndpoint
{
    public static IEndpointRouteBuilder MapAlertNotificationsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/alert-notifications")
            .RequireAuthorization();

        group.MapGet("/", async (
            bool? unreadOnly,
            int? limit,
            AlertNotificationService notifications,
            CancellationToken cancellationToken) =>
        {
            var results = await notifications.ListAsync(unreadOnly ?? false, limit, cancellationToken);
            return Results.Ok(results);
        });

        group.MapPost("/{notificationId:guid}/read", async (
            Guid notificationId,
            AlertNotificationService notifications,
            CancellationToken cancellationToken) =>
        {
            var result = await notifications.MarkReadAsync(notificationId, cancellationToken);
            return ToHttpResult(result);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(ApplicationResult<AlertNotificationDto> result)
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
