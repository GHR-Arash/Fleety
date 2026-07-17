using Fleety.Application.Dashboard;

namespace Fleety.Web.Api;

public static class DashboardEndpoint
{
    public static IEndpointRouteBuilder MapDashboardEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/dashboard/summary", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            DashboardSummaryService dashboard,
            CancellationToken cancellationToken) =>
        {
            var summary = await dashboard.GetSummaryAsync(
                new DashboardSummaryRequest(vehicleGroupId, from, to),
                cancellationToken);

            return summary is null ? Results.NotFound() : Results.Ok(summary);
        }).RequireAuthorization();

        return endpoints;
    }
}
