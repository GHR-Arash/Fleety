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

        group.MapGet("/idle-vehicles.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            OperationalCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportIdleVehiclesAsync(
                new VehicleActivityReportRequest(vehicleGroupId, from, to, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/offline-vehicles.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            OperationalCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportOfflineVehiclesAsync(
                new VehicleActivityReportRequest(vehicleGroupId, from, to, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/driver-activity.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            OperationalCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportDriverActivityAsync(
                new VehicleActivityReportRequest(vehicleGroupId, from, to, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/maintenance.csv", async (
            Guid? vehicleGroupId,
            string? status,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            OperationalCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportMaintenanceAsync(
                new MaintenanceCsvExportRequest(vehicleGroupId, status, from, to, limit),
                cancellationToken);

            return CsvFile(result);
        });

        return endpoints;
    }

    private static IResult CsvFile(OperationalCsvExportResult result) =>
        Results.File(
            Encoding.UTF8.GetBytes(result.Content),
            VehicleActivityCsvExportService.ContentType,
            result.FileName);
}
