using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Domain.Tests.Maintenance;

public sealed class MaintenanceRecordTests
{
    [Fact]
    public void Constructor_CreatesScheduledRecord()
    {
        var scheduledAt = DateTimeOffset.UtcNow.AddDays(1);

        var record = NewRecord(scheduledAt: scheduledAt, notes: " Service ");

        Assert.Equal(MaintenanceRecordStatuses.Scheduled, record.Status);
        Assert.Equal(scheduledAt, record.ScheduledAt);
        Assert.Equal("Service", record.Notes);
    }

    [Fact]
    public void Complete_CapturesReadingsAndCost()
    {
        var completedAt = DateTimeOffset.UtcNow;
        var record = NewRecord();

        record.Complete(completedAt, 125_000, 450, 800, " Done ");

        Assert.True(record.IsCompleted);
        Assert.Equal(completedAt, record.CompletedAt);
        Assert.Equal(125_000, record.CompletedOdometerMeters);
        Assert.Equal(450, record.CompletedEngineHours);
        Assert.Equal(800, record.CostAmount);
        Assert.Equal("Done", record.Notes);
    }

    [Fact]
    public void Cancel_MarksRecordCancelled()
    {
        var record = NewRecord();

        record.Cancel(" No parts ");

        Assert.Equal(MaintenanceRecordStatuses.Cancelled, record.Status);
        Assert.NotNull(record.CancelledAt);
        Assert.Equal("No parts", record.Notes);
    }

    [Fact]
    public void Complete_RejectsNegativeReadings()
    {
        var record = NewRecord();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            record.Complete(DateTimeOffset.UtcNow, -1, null, null, null));

        Assert.Equal(MaintenanceRecordStatuses.Scheduled, record.Status);
        Assert.Null(record.CompletedAt);
        Assert.Null(record.CompletedOdometerMeters);
    }

    [Fact]
    public void Complete_RejectsDefaultTimestamp()
    {
        var record = NewRecord();

        Assert.Throws<ArgumentException>(() =>
            record.Complete(default, null, null, null, null));

        Assert.Equal(MaintenanceRecordStatuses.Scheduled, record.Status);
        Assert.Null(record.CompletedAt);
    }

    [Fact]
    public void Complete_RejectsCompletedRecord()
    {
        var record = NewRecord();
        record.Complete(DateTimeOffset.UtcNow, null, null, null, null);

        Assert.Throws<InvalidOperationException>(() =>
            record.Complete(DateTimeOffset.UtcNow, null, null, null, null));
    }

    private static MaintenanceRecord NewRecord(
        DateTimeOffset? scheduledAt = null,
        string? notes = null) =>
        new(
            MaintenanceRecordId.New(),
            OrganizationId.New(),
            MaintenancePlanId.New(),
            VehicleId.New(),
            VehicleGroupId.New(),
            scheduledAt ?? DateTimeOffset.UtcNow,
            notes);
}
