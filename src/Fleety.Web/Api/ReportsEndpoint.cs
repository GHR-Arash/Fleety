using System.Text;
using Fleety.Application.Reports;

namespace Fleety.Web.Api;

public static class ReportsEndpoint
{
    public static IEndpointRouteBuilder MapReportsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/reports")
            .RequireAuthorization();

        group.MapGet("/vehicle-activity.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            VehicleActivityReportService report,
            CancellationToken cancellationToken) =>
        {
            var result = await report.ExportCsvAsync(
                new VehicleActivityReportRequest(vehicleGroupId, from, to, limit),
                cancellationToken);

            return Results.File(
                Encoding.UTF8.GetBytes(result.Content),
                VehicleActivityCsvExportService.ContentType,
                result.FileName);
        });

        return endpoints;
    }
}
