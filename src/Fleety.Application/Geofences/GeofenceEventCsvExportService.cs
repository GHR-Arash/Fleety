using System.Globalization;
using System.Text;

namespace Fleety.Application.Geofences;

public sealed class GeofenceEventCsvExportService(GeofenceEventHistoryService history)
{
    public const string ContentType = "text/csv; charset=utf-8";

    private static readonly string[] Headers =
    [
        "EventId",
        "OrganizationId",
        "VehicleId",
        "VehicleGroupId",
        "PlateNumber",
        "GeofenceId",
        "GeofenceName",
        "GeofenceCategory",
        "EventType",
        "OccurredAt",
        "SourceTelemetryRecordId",
        "Latitude",
        "Longitude"
    ];

    public async Task<GeofenceEventCsvExportResult> ExportAsync(
        GeofenceEventHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var events = await history.ListAsync(request, cancellationToken);
        var csv = BuildCsv(events);
        var filename = $"fleety-geofence-events-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv";

        return new GeofenceEventCsvExportResult(filename, csv);
    }

    public static string BuildCsv(IEnumerable<GeofenceEventHistoryDto> events)
    {
        var builder = new StringBuilder();
        AppendRow(builder, Headers);

        foreach (var geofenceEvent in events)
        {
            AppendRow(builder,
            [
                geofenceEvent.EventId.ToString(),
                geofenceEvent.OrganizationId.ToString(),
                geofenceEvent.Vehicle.Id.ToString(),
                geofenceEvent.Vehicle.VehicleGroupId.ToString(),
                geofenceEvent.Vehicle.PlateNumber,
                geofenceEvent.Geofence.Id.ToString(),
                geofenceEvent.Geofence.Name,
                geofenceEvent.Geofence.Category,
                geofenceEvent.EventType,
                FormatTimestamp(geofenceEvent.OccurredAt),
                geofenceEvent.SourceTelemetryRecordId.ToString(),
                FormatNumber(geofenceEvent.Latitude),
                FormatNumber(geofenceEvent.Longitude)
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
        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
