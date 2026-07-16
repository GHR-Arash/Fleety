using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;

namespace Fleety.Domain.Tests.Trips;

public sealed class TripTests
{
    [Fact]
    public void Constructor_StartsActiveTripAndAddsFirstRoutePoint()
    {
        var record = NewTelemetryRecord();

        var trip = new Trip(TripId.New(), record, DriverId.New());

        Assert.Equal(record.OrganizationId, trip.OrganizationId);
        Assert.Equal(record.VehicleId, trip.VehicleId);
        Assert.Equal(TripStatuses.Active, trip.Status);
        Assert.Equal(record.Id, trip.StartTelemetryRecordId);
        Assert.Equal(record.Id, trip.LastTelemetryRecordId);
        Assert.Equal(record.DeviceTimestamp, trip.StartedAt);
        Assert.Equal(record.DeviceTimestamp, trip.LastMovementAt);
        Assert.Equal(1, trip.RoutePointCount);
        Assert.Single(trip.RoutePoints);
    }

    [Fact]
    public void ApplyTelemetry_AppendsRoutePointAndDistance()
    {
        var start = NewTelemetryRecord(latitude: 35.6892, longitude: 51.3890);
        var next = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddSeconds(30),
            latitude: 35.6900,
            longitude: 51.4000);
        var trip = new Trip(TripId.New(), start);

        var changed = trip.ApplyTelemetry(next, isMoving: true);

        Assert.True(changed);
        Assert.Equal(next.Id, trip.LastTelemetryRecordId);
        Assert.Equal(next.DeviceTimestamp, trip.LastMovementAt);
        Assert.Equal(2, trip.RoutePointCount);
        Assert.True(trip.DistanceMeters > 0);
    }

    [Fact]
    public void ApplyTelemetry_IgnoresDuplicateTelemetry()
    {
        var start = NewTelemetryRecord();
        var trip = new Trip(TripId.New(), start);

        var changed = trip.ApplyTelemetry(start, isMoving: true);

        Assert.False(changed);
        Assert.Equal(1, trip.RoutePointCount);
    }

    [Fact]
    public void ApplyTelemetry_IgnoresOutOfOrderTelemetry()
    {
        var start = NewTelemetryRecord();
        var older = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddSeconds(-1),
            latitude: 35.7,
            longitude: 51.4);
        var trip = new Trip(TripId.New(), start);

        var changed = trip.ApplyTelemetry(older, isMoving: true);

        Assert.False(changed);
        Assert.Equal(start.Id, trip.LastTelemetryRecordId);
        Assert.Equal(1, trip.RoutePointCount);
    }

    [Fact]
    public void End_CompletesActiveTrip()
    {
        var start = NewTelemetryRecord();
        var stop = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddMinutes(10),
            latitude: 35.7,
            longitude: 51.4);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(stop, isMoving: false);

        var ended = trip.End(stop);

        Assert.True(ended);
        Assert.False(trip.IsActive);
        Assert.Equal(TripStatuses.Completed, trip.Status);
        Assert.Equal(stop.Id, trip.EndTelemetryRecordId);
        Assert.Equal(stop.DeviceTimestamp, trip.EndedAt);
    }

    [Fact]
    public void RecalculateFromTelemetry_RebuildsRoutePointsAndDistance()
    {
        var start = NewTelemetryRecord(latitude: 35.6892, longitude: 51.3890);
        var end = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddMinutes(10),
            latitude: 35.7000,
            longitude: 51.4100);
        var missed = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddMinutes(5),
            latitude: 35.6950,
            longitude: 51.4000);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(end, isMoving: true);
        var originalDistance = trip.DistanceMeters;

        trip.RecalculateFromTelemetry([end, missed, start]);

        Assert.Equal(3, trip.RoutePointCount);
        Assert.Equal([start.Id, missed.Id, end.Id], trip.RoutePoints.Select(point => point.SourceTelemetryRecordId));
        Assert.True(trip.DistanceMeters > originalDistance);
        Assert.Equal(end.Id, trip.LastTelemetryRecordId);
        Assert.Equal(end.DeviceTimestamp, trip.LastTelemetryAt);
    }

    private static TelemetryRecord NewTelemetryRecord(
        double latitude = 35.6892,
        double longitude = 51.3890) =>
        NewTelemetryRecord(
            OrganizationId.New(),
            VehicleId.New(),
            DateTimeOffset.UtcNow,
            latitude,
            longitude);

    private static TelemetryRecord NewTelemetryRecord(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(1),
            latitude,
            longitude,
            speedKph: 42,
            ignitionOn: true);
}
