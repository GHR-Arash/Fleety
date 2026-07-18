using Fleety.Application.Dashboard;
using Fleety.Application.Identity;
using Fleety.Application.Reports;

namespace Fleety.Web.Api;

public static class DashboardEndpoint
{
    public static IEndpointRouteBuilder MapDashboardEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/dashboard/summary", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            DateOnly? fromDate,
            DateOnly? toDate,
            DashboardSummaryService dashboard,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var summary = await dashboard.GetSummaryAsync(
                new DashboardSummaryRequest(vehicleGroupId, window.From, window.To),
                cancellationToken);

            return summary is null ? Results.NotFound() : Results.Ok(summary);
        }).RequireAuthorization();

        return endpoints;
    }

    private static async Task<(DateTimeOffset? From, DateTimeOffset? To)> ResolveReportWindowAsync(
        DateTimeOffset? from,
        DateTimeOffset? to,
        DateOnly? fromDate,
        DateOnly? toDate,
        OrganizationTimeZoneService timeZones,
        CancellationToken cancellationToken)
    {
        if (from is not null && to is not null)
        {
            return (from, to);
        }

        var timeZone = await timeZones.GetCurrentTimeZoneAsync(cancellationToken);
        return (
            from ?? (fromDate is null ? null : OrganizationReportTime.StartOfDay(fromDate.Value, timeZone)),
            to ?? (toDate is null ? null : OrganizationReportTime.EndOfDay(toDate.Value, timeZone)));
    }
}
