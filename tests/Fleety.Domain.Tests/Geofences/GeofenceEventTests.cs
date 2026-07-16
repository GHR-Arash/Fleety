using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Tests.Geofences;

public sealed class GeofenceEventTests
{
    [Fact]
    public void Constructor_CreatesGeofenceEvent()
    {
        var occurredAt = new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero);

        var geofenceEvent = new GeofenceEvent(
            GeofenceEventId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            GeofenceEventTypes.Entered,
            occurredAt,
            35.6892,
            51.3890);

        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.Equal(occurredAt, geofenceEvent.OccurredAt);
        Assert.Equal(35.6892, geofenceEvent.Latitude);
        Assert.Equal(51.3890, geofenceEvent.Longitude);
    }

    [Fact]
    public void Constructor_RejectsUnsupportedEventType()
    {
        Assert.Throws<ArgumentException>(() => new GeofenceEvent(
            GeofenceEventId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            "Unsupported",
            DateTimeOffset.UtcNow,
            35,
            51));
    }

    [Theory]
    [InlineData(91, 51)]
    [InlineData(35, 181)]
    [InlineData(double.NaN, 51)]
    public void Constructor_RejectsInvalidCoordinates(double latitude, double longitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeofenceEvent(
            GeofenceEventId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            GeofenceEventTypes.Entered,
            DateTimeOffset.UtcNow,
            latitude,
            longitude));
    }
}
