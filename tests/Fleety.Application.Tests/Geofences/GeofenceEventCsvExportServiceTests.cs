using Fleety.Application.Geofences;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Geofences;

public sealed class GeofenceEventCsvExportServiceTests
{
    [Fact]
    public void BuildCsv_WritesHeadersAndFormattedRows()
    {
        var eventId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var geofenceId = Guid.NewGuid();
        var telemetryId = Guid.NewGuid();
        var occurredAt = new DateTimeOffset(2026, 7, 15, 10, 15, 30, TimeSpan.Zero);

        var csv = GeofenceEventCsvExportService.BuildCsv([
            new GeofenceEventHistoryDto(
                eventId,
                organizationId,
                new GeofenceEventVehicleDto(vehicleId, groupId, "FLT-100"),
                new GeofenceEventGeofenceDto(geofenceId, "Depot", "Operations"),
                GeofenceEventTypes.Entered,
                occurredAt,
                telemetryId,
                35.68923456,
                51.38908765)
        ]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("EventId,OrganizationId,VehicleId,VehicleGroupId,PlateNumber,GeofenceId,GeofenceName,GeofenceCategory,EventType,OccurredAt,SourceTelemetryRecordId,Latitude,Longitude", lines[0]);
        Assert.Contains(eventId.ToString(), lines[1]);
        Assert.Contains("FLT-100", lines[1]);
        Assert.Contains("Depot", lines[1]);
        Assert.Contains("2026-07-15T10:15:30.0000000+00:00", lines[1]);
        Assert.Contains("35.689235", lines[1]);
        Assert.Contains("51.389088", lines[1]);
    }

    [Fact]
    public void BuildCsv_EscapesSpecialCellsAndFormulaPrefixes()
    {
        var csv = GeofenceEventCsvExportService.BuildCsv([
            new GeofenceEventHistoryDto(
                Guid.NewGuid(),
                Guid.NewGuid(),
                new GeofenceEventVehicleDto(Guid.NewGuid(), Guid.NewGuid(), "=SUM(1,2)"),
                new GeofenceEventGeofenceDto(Guid.NewGuid(), "Depot \"A\"\nNorth", "+Ops"),
                GeofenceEventTypes.Exited,
                DateTimeOffset.UnixEpoch,
                Guid.NewGuid(),
                35,
                51)
        ]);

        Assert.Contains("\"'=SUM(1,2)\"", csv);
        Assert.Contains("\"Depot \"\"A\"\"", csv);
        Assert.Contains("'+Ops", csv);
    }

    [Fact]
    public async Task ExportAsync_ReusesAuthorizedHistoryList()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new GeofenceEventHistoryServiceTests.InMemoryGeofenceEventHistoryRepository([
            GeofenceEventHistoryServiceTests.NewEventRow(organizationId.Value, allowedGroupId, "ALLOW"),
            GeofenceEventHistoryServiceTests.NewEventRow(organizationId.Value, blockedGroupId, "BLOCK")
        ]);
        var history = new GeofenceEventHistoryService(
            new GeofenceEventHistoryServiceTests.TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);
        var exporter = new GeofenceEventCsvExportService(history);

        var result = await exporter.ExportAsync(new(null, null, null, null, null, null, null));

        Assert.EndsWith(".csv", result.FileName, StringComparison.Ordinal);
        Assert.Contains("ALLOW", result.Content);
        Assert.DoesNotContain("BLOCK", result.Content);
    }

    [Fact]
    public void BuildCsv_ReturnsHeaderOnlyCsvForNoRows()
    {
        var csv = GeofenceEventCsvExportService.BuildCsv([]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.StartsWith("EventId,OrganizationId,VehicleId", lines[0], StringComparison.Ordinal);
    }
}
