using System.Globalization;
using System.Text;

namespace Fleety.Application.Trips;

public sealed class TripCsvExportService(TripHistoryService tripHistory)
{
    public const string ContentType = "text/csv; charset=utf-8";

    private static readonly string[] Headers =
    [
        "TripId",
        "VehicleId",
        "VehicleGroupId",
        "PlateNumber",
        "DriverId",
        "DriverName",
        "Status",
        "StartedAt",
        "EndedAt",
        "LastTelemetryAt",
        "DurationSeconds",
        "DistanceMeters",
        "RoutePointCount"
    ];

    public async Task<TripCsvExportResult> ExportAsync(
        TripHistoryListRequest request,
        CancellationToken cancellationToken = default)
    {
        var trips = await tripHistory.ListAsync(request, cancellationToken);
        var csv = BuildCsv(trips);
        var filename = $"fleety-trips-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv";

        return new TripCsvExportResult(filename, csv);
    }

    public static string BuildCsv(IEnumerable<TripSummaryDto> trips)
    {
        var builder = new StringBuilder();
        AppendRow(builder, Headers);

        foreach (var trip in trips)
        {
            AppendRow(builder,
            [
                trip.TripId.ToString(),
                trip.Vehicle.Id.ToString(),
                trip.Vehicle.VehicleGroupId.ToString(),
                trip.Vehicle.PlateNumber,
                trip.Driver?.Id.ToString() ?? string.Empty,
                trip.Driver?.DisplayName ?? string.Empty,
                trip.Status,
                FormatTimestamp(trip.StartedAt),
                trip.EndedAt is null ? string.Empty : FormatTimestamp(trip.EndedAt.Value),
                FormatTimestamp(trip.LastTelemetryAt),
                FormatNumber(trip.DurationSeconds),
                FormatNumber(trip.DistanceMeters),
                trip.RoutePointCount.ToString(CultureInfo.InvariantCulture)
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

    private static string FormatTimestamp(DateTimeOffset timestamp)
    {
        return timestamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
    }

    private static string FormatNumber(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}

public sealed record TripCsvExportResult(string FileName, string Content);
