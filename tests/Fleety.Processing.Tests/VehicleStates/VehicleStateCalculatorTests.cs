using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.VehicleStates;

namespace Fleety.Processing.Tests.VehicleStates;

public sealed class VehicleStateCalculatorTests
{
    [Fact]
    public void CalculateStatus_ReturnsMovingWhenIgnitionOnAndSpeedAboveThreshold()
    {
        var calculator = NewCalculator();
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: true);

        var status = calculator.CalculateStatus(record, DateTimeOffset.UtcNow);

        Assert.Equal(LatestVehicleStateStatuses.Moving, status);
    }

    [Fact]
    public void CalculateStatus_ReturnsIdleWhenIgnitionOnAndSpeedAtThreshold()
    {
        var calculator = NewCalculator();
        var record = NewTelemetryRecord(speedKph: 5, ignitionOn: true);

        var status = calculator.CalculateStatus(record, DateTimeOffset.UtcNow);

        Assert.Equal(LatestVehicleStateStatuses.Idle, status);
    }

    [Fact]
    public void CalculateStatus_ReturnsStoppedWhenIgnitionOff()
    {
        var calculator = NewCalculator();
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: false);

        var status = calculator.CalculateStatus(record, DateTimeOffset.UtcNow);

        Assert.Equal(LatestVehicleStateStatuses.Stopped, status);
    }

    [Fact]
    public void CalculateStatus_ReturnsOfflineWhenTelemetryIsPastOfflineTimeout()
    {
        var now = DateTimeOffset.UtcNow;
        var calculator = NewCalculator();
        var record = NewTelemetryRecord(deviceTimestamp: now.AddMinutes(-6), speedKph: 42, ignitionOn: true);

        var status = calculator.CalculateStatus(record, now);

        Assert.Equal(LatestVehicleStateStatuses.Offline, status);
    }

    [Fact]
    public void CalculateStatus_ReturnsUnknownWhenTelemetryIsInsufficient()
    {
        var calculator = NewCalculator();
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: null);

        var status = calculator.CalculateStatus(record, DateTimeOffset.UtcNow);

        Assert.Equal(LatestVehicleStateStatuses.Unknown, status);
    }

    private static VehicleStateCalculator NewCalculator() =>
        new(new VehicleStateProcessingOptions());

    private static TelemetryRecord NewTelemetryRecord(
        DateTimeOffset? deviceTimestamp = null,
        double? speedKph = null,
        bool? ignitionOn = null)
    {
        return new TelemetryRecord(
            TelemetryRecordId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            deviceTimestamp ?? DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            35.6892,
            51.3890,
            speedKph: speedKph,
            ignitionOn: ignitionOn);
    }
}
