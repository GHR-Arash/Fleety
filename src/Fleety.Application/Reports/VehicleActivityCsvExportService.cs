using System.Globalization;
using System.Text;

namespace Fleety.Application.Reports;

public static class VehicleActivityCsvExportService
{
    public const string ContentType = "text/csv; charset=utf-8";

    private static readonly string[] Headers =
    [
        "VehicleId",
        "VehicleGroupId",
        "PlateNumber",
        "ActiveDriverId",
        "ActiveDriverName",
        "LatestStatus",
        "LastTelemetryAt",
        "LastReceivedAt",
        "TripCount",
        "CompletedTripCount",
        "ActiveTripCount",
        "DistanceMeters",
        "DurationSeconds",
        "RoutePointCount"
    ];

    public static string BuildCsv(IEnumerable<VehicleActivityReportRow> rows) =>
        BuildCsv(rows, TimeZoneInfo.Utc);

    public static string BuildCsv(IEnumerable<VehicleActivityReportRow> rows, TimeZoneInfo timeZone)
    {
        var builder = new StringBuilder();
        AppendRow(builder, Headers);

        foreach (var row in rows)
        {
            AppendRow(builder,
            [
                row.VehicleId.ToString(),
                row.VehicleGroupId.ToString(),
                row.PlateNumber,
                row.ActiveDriverId?.ToString() ?? string.Empty,
                row.ActiveDriverName ?? string.Empty,
                row.LatestStatus,
                row.LastTelemetryAt is null ? string.Empty : OrganizationReportTime.FormatTimestamp(row.LastTelemetryAt.Value, timeZone),
                row.LastReceivedAt is null ? string.Empty : OrganizationReportTime.FormatTimestamp(row.LastReceivedAt.Value, timeZone),
                row.TripCount.ToString(CultureInfo.InvariantCulture),
                row.CompletedTripCount.ToString(CultureInfo.InvariantCulture),
                row.ActiveTripCount.ToString(CultureInfo.InvariantCulture),
                FormatNumber(row.DistanceMeters),
                FormatNumber(row.DurationSeconds),
                row.RoutePointCount.ToString(CultureInfo.InvariantCulture)
            ]);
        }

        return builder.ToString();
    }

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

        if (!mustQuote)
        {
            return safe;
        }

        return $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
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

    private static string FormatNumber(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
