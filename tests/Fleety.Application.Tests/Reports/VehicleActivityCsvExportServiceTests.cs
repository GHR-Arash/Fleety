using Fleety.Application.Reports;

namespace Fleety.Application.Tests.Reports;

public sealed class VehicleActivityCsvExportServiceTests
{
    [Fact]
    public void BuildCsv_WritesHeadersAndFormattedRows()
    {
        var vehicleId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var lastTelemetryAt = new DateTimeOffset(2026, 7, 14, 10, 15, 30, TimeSpan.Zero);

        var csv = VehicleActivityCsvExportService.BuildCsv([
            new VehicleActivityReportRow(
                vehicleId,
                groupId,
                "FLT-100",
                driverId,
                "Driver One",
                "Moving",
                lastTelemetryAt,
                lastTelemetryAt.AddSeconds(2),
                3,
                2,
                1,
                1234.5678,
                456.789,
                9)
        ]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("VehicleId,VehicleGroupId,PlateNumber,ActiveDriverId,ActiveDriverName,LatestStatus,LastTelemetryAt,LastReceivedAt,TripCount,CompletedTripCount,ActiveTripCount,DistanceMeters,DurationSeconds,RoutePointCount", lines[0]);
        Assert.Contains(vehicleId.ToString(), lines[1]);
        Assert.Contains("FLT-100", lines[1]);
        Assert.Contains("2026-07-14T10:15:30.0000000+00:00", lines[1]);
        Assert.Contains("1234.568", lines[1]);
        Assert.Contains("456.789", lines[1]);
    }

    [Fact]
    public void BuildCsv_EscapesSpecialCellsAndFormulaPrefixes()
    {
        var csv = VehicleActivityCsvExportService.BuildCsv([
            new VehicleActivityReportRow(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "=SUM(1,2)",
                Guid.NewGuid(),
                "Driver \"Quoted\"\nName",
                "Moving",
                null,
                null,
                0,
                0,
                0,
                0,
                0,
                0)
        ]);

        Assert.Contains("\"'=SUM(1,2)\"", csv);
        Assert.Contains("\"Driver \"\"Quoted\"\"", csv);
    }

    [Fact]
    public void BuildCsv_LeavesOptionalDriverAndTimestampCellsEmpty()
    {
        var csv = VehicleActivityCsvExportService.BuildCsv([
            new VehicleActivityReportRow(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "FLT-200",
                null,
                null,
                "Unknown",
                null,
                null,
                0,
                0,
                0,
                0,
                0,
                0)
        ]);

        var line = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.Contains(",FLT-200,,,Unknown,,,0,0,0,0,0,0", line);
    }

    [Fact]
    public void BuildCsv_ReturnsHeaderOnlyForNoRows()
    {
        var csv = VehicleActivityCsvExportService.BuildCsv([]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.StartsWith("VehicleId,VehicleGroupId,PlateNumber", lines[0], StringComparison.Ordinal);
    }

    [Fact]
    public void BuildCsv_FormatsTimestampsInRequestedTimezone()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneInfo.Utc.Id);
        var lastTelemetryAt = new DateTimeOffset(2026, 7, 14, 10, 15, 30, TimeSpan.FromHours(3));

        var csv = VehicleActivityCsvExportService.BuildCsv([
            new VehicleActivityReportRow(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "FLT-300",
                null,
                null,
                "Moving",
                lastTelemetryAt,
                lastTelemetryAt,
                0,
                0,
                0,
                0,
                0,
                0)
        ], timeZone);

        Assert.Contains("2026-07-14T07:15:30.0000000+00:00", csv);
    }
}
