using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Tests.Geofences;

public sealed class GeofenceVehicleStateTests
{
    [Fact]
    public void Constructor_CreatesState()
    {
        var timestamp = new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero);
        var telemetryRecordId = TelemetryRecordId.New();

        var state = new GeofenceVehicleState(
            OrganizationId.New(),
            VehicleId.New(),
            GeofenceId.New(),
            telemetryRecordId,
            timestamp,
            isInside: true);

        Assert.Equal(telemetryRecordId, state.LastTelemetryRecordId);
        Assert.Equal(timestamp, state.LastTelemetryAt);
        Assert.True(state.IsInside);
    }

    [Fact]
    public void ApplyTelemetry_UpdatesNewerState()
    {
        var state = NewState(isInside: false);
        var nextTelemetryId = TelemetryRecordId.New();
        var nextTimestamp = state.LastTelemetryAt.AddMinutes(1);

        var changed = state.ApplyTelemetry(nextTelemetryId, nextTimestamp, isInside: true);

        Assert.True(changed);
        Assert.Equal(nextTelemetryId, state.LastTelemetryRecordId);
        Assert.Equal(nextTimestamp, state.LastTelemetryAt);
        Assert.True(state.IsInside);
    }

    [Fact]
    public void ApplyTelemetry_IgnoresOlderOrSameTimestamp()
    {
        var state = NewState(isInside: false);
        var originalTelemetryId = state.LastTelemetryRecordId;

        var olderChanged = state.ApplyTelemetry(
            TelemetryRecordId.New(),
            state.LastTelemetryAt.AddSeconds(-1),
            isInside: true);
        var sameChanged = state.ApplyTelemetry(
            TelemetryRecordId.New(),
            state.LastTelemetryAt,
            isInside: true);

        Assert.False(olderChanged);
        Assert.False(sameChanged);
        Assert.Equal(originalTelemetryId, state.LastTelemetryRecordId);
        Assert.False(state.IsInside);
    }

    private static GeofenceVehicleState NewState(bool isInside) =>
        new(
            OrganizationId.New(),
            VehicleId.New(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero),
            isInside);
}
