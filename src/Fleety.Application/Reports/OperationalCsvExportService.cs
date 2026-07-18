using System.Globalization;
using System.Text;
using Fleety.Application.Identity;
using Fleety.Application.Maintenance;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Reports;

public sealed class OperationalCsvExportService(
    VehicleActivityReportService vehicleActivityReports,
    MaintenanceRecordService maintenanceRecords,
    OrganizationTimeZoneService timeZones)
{
    private static readonly string[] MaintenanceHeaders =
    [
        "MaintenanceRecordId",
        "OrganizationId",
        "MaintenancePlanId",
        "VehicleId",
        "VehicleGroupId",
        "ScheduledAt",
        "CompletedAt",
        "CompletedOdometerMeters",
        "CompletedEngineHours",
        "CostAmount",
        "Status",
        "Notes"
    ];

    /// <summary>
    /// Exports currently idle vehicles from the authorized vehicle activity report path.
    /// </summary>
    public async Task<OperationalCsvExportResult> ExportIdleVehiclesAsync(
        VehicleActivityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await vehicleActivityReports.ListAsync(request, cancellationToken);
        var timeZone = await timeZones.GetCurrentTimeZoneAsync(cancellationToken);
        var csv = VehicleActivityCsvExportService.BuildCsv(
            rows.Where(row => row.LatestStatus == LatestVehicleStateStatuses.Idle),
            timeZone);
        return new OperationalCsvExportResult(
            $"fleety-idle-vehicles-{TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone):yyyyMMdd-HHmmss}.csv",
            csv);
    }

    /// <summary>
    /// Exports currently offline vehicles from the authorized vehicle activity report path.
    /// </summary>
    public async Task<OperationalCsvExportResult> ExportOfflineVehiclesAsync(
        VehicleActivityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await vehicleActivityReports.ListAsync(request, cancellationToken);
        var timeZone = await timeZones.GetCurrentTimeZoneAsync(cancellationToken);
        var csv = VehicleActivityCsvExportService.BuildCsv(
            rows.Where(row => row.LatestStatus == LatestVehicleStateStatuses.Offline),
            timeZone);
        return new OperationalCsvExportResult(
            $"fleety-offline-vehicles-{TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone):yyyyMMdd-HHmmss}.csv",
            csv);
    }

    /// <summary>
    /// Exports active driver-to-vehicle activity from authorized vehicle activity rows.
    /// </summary>
    public async Task<OperationalCsvExportResult> ExportDriverActivityAsync(
        VehicleActivityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await vehicleActivityReports.ListAsync(request, cancellationToken);
        var timeZone = await timeZones.GetCurrentTimeZoneAsync(cancellationToken);
        var csv = VehicleActivityCsvExportService.BuildCsv(
            rows.Where(row => row.ActiveDriverId is not null),
            timeZone);
        return new OperationalCsvExportResult(
            $"fleety-driver-activity-{TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone):yyyyMMdd-HHmmss}.csv",
            csv);
    }

    /// <summary>
    /// Exports authorized maintenance records with optional group, status, and schedule window filters.
    /// </summary>
    public async Task<OperationalCsvExportResult> ExportMaintenanceAsync(
        MaintenanceCsvExportRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await maintenanceRecords.ListAsync(cancellationToken);
        var filtered = rows
            .Where(row => request.VehicleGroupId is null || row.VehicleGroupId == request.VehicleGroupId.Value)
            .Where(row => string.IsNullOrWhiteSpace(request.Status) || row.Status == request.Status)
            .Where(row => request.From is null || row.ScheduledAt >= request.From.Value)
            .Where(row => request.To is null || row.ScheduledAt <= request.To.Value)
            .Take(NormalizeLimit(request.Limit));

        var timeZone = await timeZones.GetCurrentTimeZoneAsync(cancellationToken);

        return new OperationalCsvExportResult(
            $"fleety-maintenance-{TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone):yyyyMMdd-HHmmss}.csv",
            BuildMaintenanceCsv(filtered, timeZone));
    }

    /// <summary>
    /// Builds a spreadsheet-safe CSV document for maintenance record exports.
    /// </summary>
    public static string BuildMaintenanceCsv(IEnumerable<MaintenanceRecordDto> rows) =>
        BuildMaintenanceCsv(rows, TimeZoneInfo.Utc);

    /// <summary>
    /// Builds a spreadsheet-safe CSV document for maintenance records in the selected timezone.
    /// </summary>
    public static string BuildMaintenanceCsv(IEnumerable<MaintenanceRecordDto> rows, TimeZoneInfo timeZone)
    {
        var builder = new StringBuilder();
        AppendRow(builder, MaintenanceHeaders);

        foreach (var row in rows)
        {
            AppendRow(builder,
            [
                row.Id.ToString(),
                row.OrganizationId.ToString(),
                row.MaintenancePlanId.ToString(),
                row.VehicleId.ToString(),
                row.VehicleGroupId.ToString(),
                OrganizationReportTime.FormatTimestamp(row.ScheduledAt, timeZone),
                row.CompletedAt is null ? string.Empty : OrganizationReportTime.FormatTimestamp(row.CompletedAt.Value, timeZone),
                row.CompletedOdometerMeters?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                row.CompletedEngineHours?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                row.CostAmount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                row.Status,
                row.Notes ?? string.Empty
            ]);
        }

        return builder.ToString();
    }

    private static int NormalizeLimit(int? limit) =>
        Math.Clamp(limit ?? 500, 1, 1000);

    private static void AppendRow(StringBuilder builder, IReadOnlyList<string> cells)
    {
        for (var i = 0; i < cells.Count; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(EscapeCell(cells[i]));
        }

        builder.AppendLine();
    }

    private static string EscapeCell(string value)
    {
        var safe = HardenSpreadsheetFormula(value);
        var mustQuote = safe.Contains(',')
            || safe.Contains('"')
            || safe.Contains('\r')
            || safe.Contains('\n');

        return mustQuote ? $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : safe;
    }

    private static string HardenSpreadsheetFormula(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value[0] switch
        {
            '=' or '+' or '-' or '@' or '\t' or '\r' or '\n' => $"'{value}",
            _ => value
        };
    }

}

public sealed record MaintenanceCsvExportRequest(
    Guid? VehicleGroupId,
    string? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit);

public sealed record OperationalCsvExportResult(string FileName, string Content);
