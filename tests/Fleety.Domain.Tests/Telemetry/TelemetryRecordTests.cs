using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Tests.Telemetry;

public sealed class TelemetryRecordTests
{
    [Fact]
    public void Constructor_CreatesAcceptedTelemetryRecord()
    {
        var deviceTimestamp = DateTimeOffset.UtcNow.AddSeconds(-10);
        var receivedAt = DateTimeOffset.UtcNow;

        var record = new TelemetryRecord(
            TelemetryRecordId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            "message-1",
            deviceTimestamp,
            receivedAt,
            35.6892,
            51.3890,
            speedKph: 42.5,
            headingDegrees: 87);

        Assert.Equal("message-1", record.IdempotencyKey);
        Assert.Equal(deviceTimestamp, record.DeviceTimestamp);
        Assert.Equal(receivedAt, record.ReceivedAt);
        Assert.Equal(TelemetryValidationStatuses.Accepted, record.ValidationStatus);
    }

    [Theory]
    [InlineData(-91, 51)]
    [InlineData(91, 51)]
    [InlineData(35, -181)]
    [InlineData(35, 181)]
    public void Constructor_RejectsImpossibleCoordinates(double latitude, double longitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRecord(latitude: latitude, longitude: longitude));
    }

    [Fact]
    public void Constructor_RejectsMissingIdempotencyKey()
    {
        Assert.Throws<ArgumentException>(() => NewRecord(idempotencyKey: " "));
    }

    [Fact]
    public void Constructor_RejectsNegativeTelemetryValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRecord(speedKph: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRecord(odometerMeters: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRecord(engineHoursSeconds: -1));
    }

    private static TelemetryRecord NewRecord(
        string idempotencyKey = "message-1",
        double latitude = 35,
        double longitude = 51,
        double? speedKph = null,
        long? odometerMeters = null,
        long? engineHoursSeconds = null) =>
        new(
            TelemetryRecordId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            idempotencyKey,
            DateTimeOffset.UtcNow.AddSeconds(-10),
            DateTimeOffset.UtcNow,
            latitude,
            longitude,
            speedKph: speedKph,
            odometerMeters: odometerMeters,
            engineHoursSeconds: engineHoursSeconds);
}
