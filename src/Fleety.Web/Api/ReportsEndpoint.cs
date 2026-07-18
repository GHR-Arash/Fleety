using System.Text;
using Fleety.Application.Identity;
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
            DateOnly? fromDate,
            DateOnly? toDate,
            int? limit,
            VehicleActivityReportService report,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var result = await report.ExportCsvAsync(
                new VehicleActivityReportRequest(vehicleGroupId, window.From, window.To, limit),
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
            DateOnly? fromDate,
            DateOnly? toDate,
            int? limit,
            OperationalCsvExportService exporter,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var result = await exporter.ExportIdleVehiclesAsync(
                new VehicleActivityReportRequest(vehicleGroupId, window.From, window.To, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/offline-vehicles.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            DateOnly? fromDate,
            DateOnly? toDate,
            int? limit,
            OperationalCsvExportService exporter,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var result = await exporter.ExportOfflineVehiclesAsync(
                new VehicleActivityReportRequest(vehicleGroupId, window.From, window.To, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/driver-activity.csv", async (
            Guid? vehicleGroupId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            DateOnly? fromDate,
            DateOnly? toDate,
            int? limit,
            OperationalCsvExportService exporter,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var result = await exporter.ExportDriverActivityAsync(
                new VehicleActivityReportRequest(vehicleGroupId, window.From, window.To, limit),
                cancellationToken);

            return CsvFile(result);
        });

        group.MapGet("/maintenance.csv", async (
            Guid? vehicleGroupId,
            string? status,
            DateTimeOffset? from,
            DateTimeOffset? to,
            DateOnly? fromDate,
            DateOnly? toDate,
            int? limit,
            OperationalCsvExportService exporter,
            OrganizationTimeZoneService timeZones,
            CancellationToken cancellationToken) =>
        {
            var window = await ResolveReportWindowAsync(from, to, fromDate, toDate, timeZones, cancellationToken);
            var result = await exporter.ExportMaintenanceAsync(
                new MaintenanceCsvExportRequest(vehicleGroupId, status, window.From, window.To, limit),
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
