using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Tests.Telemetry;

public sealed class LatestVehicleStateTests
{
    [Fact]
    public void Constructor_CopiesLatestTelemetryValues()
    {
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var updatedAt = DateTimeOffset.UtcNow;

        var state = new LatestVehicleState(record, LatestVehicleStateStatuses.Moving, updatedAt);

        Assert.Equal(record.OrganizationId, state.OrganizationId);
        Assert.Equal(record.VehicleId, state.VehicleId);
        Assert.Equal(record.Id, state.LastTelemetryRecordId);
        Assert.Equal(LatestVehicleStateStatuses.Moving, state.Status);
        Assert.Equal(record.Latitude, state.Latitude);
        Assert.Equal(record.Longitude, state.Longitude);
        Assert.Equal(record.SpeedKph, state.SpeedKph);
        Assert.Equal(record.HeadingDegrees, state.HeadingDegrees);
        Assert.Equal(record.DeviceTimestamp, state.StatusChangedAt);
        Assert.False(state.IsStale);
    }

    [Fact]
    public void ApplyTelemetry_UpdatesStatusChangedAtOnlyWhenStatusChanges()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var first = NewTelemetryRecord(organizationId, vehicleId, new DateTimeOffset(2026, 7, 15, 8, 0, 0, TimeSpan.Zero));
        var second = NewTelemetryRecord(organizationId, vehicleId, first.DeviceTimestamp.AddMinutes(1));
        var third = NewTelemetryRecord(organizationId, vehicleId, first.DeviceTimestamp.AddMinutes(2));
        var state = new LatestVehicleState(first, LatestVehicleStateStatuses.Idle, DateTimeOffset.UtcNow);

        state.ApplyTelemetry(second, LatestVehicleStateStatuses.Idle, DateTimeOffset.UtcNow.AddMinutes(1));
        var unchanged = state.StatusChangedAt;
        state.ApplyTelemetry(third, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow.AddMinutes(2));

        Assert.Equal(first.DeviceTimestamp, unchanged);
        Assert.Equal(third.DeviceTimestamp, state.StatusChangedAt);
    }

    [Fact]
    public void ApplyTelemetry_IgnoresOlderDeviceTimestamp()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var current = NewTelemetryRecord(organizationId, vehicleId, DateTimeOffset.UtcNow, latitude: 35);
        var older = NewTelemetryRecord(organizationId, vehicleId, current.DeviceTimestamp.AddSeconds(-10), latitude: 36);
        var state = new LatestVehicleState(current, LatestVehicleStateStatuses.Idle, DateTimeOffset.UtcNow);

        var changed = state.ApplyTelemetry(older, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow.AddSeconds(1));

        Assert.False(changed);
        Assert.Equal(current.Id, state.LastTelemetryRecordId);
        Assert.Equal(35, state.Latitude);
        Assert.Equal(LatestVehicleStateStatuses.Idle, state.Status);
    }

    [Fact]
    public void MarkOffline_MarksStateStaleWithoutChangingLocation()
    {
        var record = NewTelemetryRecord(latitude: 35, longitude: 51);
        var state = new LatestVehicleState(record, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow);

        var changed = state.MarkOffline(DateTimeOffset.UtcNow.AddMinutes(10));

        Assert.True(changed);
        Assert.True(state.IsStale);
        Assert.Equal(LatestVehicleStateStatuses.Offline, state.Status);
        Assert.Equal(state.UpdatedAt, state.StatusChangedAt);
        Assert.Equal(35, state.Latitude);
        Assert.Equal(51, state.Longitude);
    }

    [Fact]
    public void Constructor_RejectsEmptyStatus()
    {
        var record = NewTelemetryRecord();

        var exception = Assert.Throws<ArgumentException>(() =>
            new LatestVehicleState(record, string.Empty, DateTimeOffset.UtcNow));

        Assert.Contains("status", exception.ParamName, StringComparison.OrdinalIgnoreCase);
    }

    private static TelemetryRecord NewTelemetryRecord(
        double latitude = 35.6892,
        double longitude = 51.3890,
        double? speedKph = null,
        bool? ignitionOn = null)
    {
        return NewTelemetryRecord(
            OrganizationId.New(),
            VehicleId.New(),
            DateTimeOffset.UtcNow,
            latitude,
            longitude,
            speedKph,
            ignitionOn);
    }

    private static TelemetryRecord NewTelemetryRecord(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset deviceTimestamp,
        double latitude = 35.6892,
        double longitude = 51.3890,
        double? speedKph = null,
        bool? ignitionOn = null)
    {
        return new TelemetryRecord(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            deviceTimestamp,
            DateTimeOffset.UtcNow,
            latitude,
            longitude,
            speedKph: speedKph,
            headingDegrees: 90,
            ignitionOn: ignitionOn);
    }
}
