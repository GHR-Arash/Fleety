using Fleety.Application.Maintenance;
using Fleety.Application.Reports;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Tests.Reports;

public sealed class OperationalCsvExportServiceTests
{
    [Fact]
    public void BuildMaintenanceCsv_WritesMaintenanceRowsAndHardensFormulas()
    {
        var record = new MaintenanceRecordDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateTimeOffset(2026, 7, 18, 8, 30, 0, TimeSpan.Zero),
            null,
            null,
            null,
            null,
            "=Shop note",
            MaintenanceRecordStatuses.Scheduled,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            null);

        var csv = OperationalCsvExportService.BuildMaintenanceCsv([record]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("MaintenanceRecordId,OrganizationId,MaintenancePlanId,VehicleId,VehicleGroupId,ScheduledAt,CompletedAt,CompletedOdometerMeters,CompletedEngineHours,CostAmount,Status,Notes", lines[0]);
        Assert.Contains(MaintenanceRecordStatuses.Scheduled, lines[1]);
        Assert.Contains("'=Shop note", lines[1]);
    }

    [Fact]
    public void BuildMaintenanceCsv_FormatsTimestampsInRequestedTimezone()
    {
        var record = new MaintenanceRecordDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateTimeOffset(2026, 7, 18, 8, 30, 0, TimeSpan.FromHours(3)),
            null,
            null,
            null,
            null,
            null,
            MaintenanceRecordStatuses.Scheduled,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            null);

        var csv = OperationalCsvExportService.BuildMaintenanceCsv([record], TimeZoneInfo.Utc);

        Assert.Contains("2026-07-18T05:30:00.0000000+00:00", csv);
    }
}
