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
        Assert.Null(state.PendingIsInside);
        Assert.Null(state.PendingTelemetryRecordId);
        Assert.Null(state.PendingSince);
    }

    [Fact]
    public void ApplyTelemetry_UpdatesNewerSameState()
    {
        var state = NewState(isInside: false);
        var nextTelemetryId = TelemetryRecordId.New();
        var nextTimestamp = state.LastTelemetryAt.AddMinutes(1);

        var changed = state.ApplyTelemetry(nextTelemetryId, nextTimestamp, observedIsInside: false);

        Assert.True(changed);
        Assert.Equal(nextTelemetryId, state.LastTelemetryRecordId);
        Assert.Equal(nextTimestamp, state.LastTelemetryAt);
        Assert.False(state.IsInside);
        Assert.Null(state.PendingIsInside);
    }

    [Fact]
    public void ApplyTelemetry_IgnoresOlderOrSameTimestamp()
    {
        var state = NewState(isInside: false);
        var originalTelemetryId = state.LastTelemetryRecordId;

        var olderChanged = state.ApplyTelemetry(
            TelemetryRecordId.New(),
            state.LastTelemetryAt.AddSeconds(-1),
            observedIsInside: true);
        var sameChanged = state.ApplyTelemetry(
            TelemetryRecordId.New(),
            state.LastTelemetryAt,
            observedIsInside: true);

        Assert.False(olderChanged);
        Assert.False(sameChanged);
        Assert.Equal(originalTelemetryId, state.LastTelemetryRecordId);
        Assert.False(state.IsInside);
        Assert.Null(state.PendingIsInside);
    }

    [Fact]
    public void ApplyTelemetry_StartsPendingTransitionWhenObservedStateChanges()
    {
        var state = NewState(isInside: false);
        var nextTelemetryId = TelemetryRecordId.New();
        var nextTimestamp = state.LastTelemetryAt.AddMinutes(1);

        var changed = state.ApplyTelemetry(nextTelemetryId, nextTimestamp, observedIsInside: true);

        Assert.True(changed);
        Assert.False(state.IsInside);
        Assert.True(state.PendingIsInside);
        Assert.Equal(nextTelemetryId, state.PendingTelemetryRecordId);
        Assert.Equal(nextTimestamp, state.PendingSince);
    }

    [Fact]
    public void ApplyTelemetry_ClearsPendingTransitionWhenStableStateReturns()
    {
        var state = NewState(isInside: false);
        state.ApplyTelemetry(TelemetryRecordId.New(), state.LastTelemetryAt.AddMinutes(1), observedIsInside: true);

        state.ApplyTelemetry(TelemetryRecordId.New(), state.LastTelemetryAt.AddMinutes(1), observedIsInside: false);

        Assert.False(state.IsInside);
        Assert.Null(state.PendingIsInside);
        Assert.Null(state.PendingTelemetryRecordId);
        Assert.Null(state.PendingSince);
    }

    [Fact]
    public void IsPendingTransitionReady_UsesConfiguredDebounceWindow()
    {
        var state = NewState(isInside: false);
        var pendingAt = state.LastTelemetryAt.AddMinutes(1);
        state.ApplyTelemetry(TelemetryRecordId.New(), pendingAt, observedIsInside: true);

        Assert.False(state.IsPendingTransitionReady(pendingAt.AddSeconds(59), TimeSpan.FromSeconds(60)));
        Assert.True(state.IsPendingTransitionReady(pendingAt.AddSeconds(60), TimeSpan.FromSeconds(60)));
    }

    [Fact]
    public void ConfirmPendingTransition_CommitsCandidateAndClearsPendingState()
    {
        var state = NewState(isInside: false);
        state.ApplyTelemetry(TelemetryRecordId.New(), state.LastTelemetryAt.AddMinutes(1), observedIsInside: true);

        var confirmed = state.ConfirmPendingTransition();

        Assert.True(confirmed);
        Assert.True(state.IsInside);
        Assert.Null(state.PendingIsInside);
        Assert.Null(state.PendingTelemetryRecordId);
        Assert.Null(state.PendingSince);
    }

    [Fact]
    public void ConfirmPendingTransition_ReturnsFalseWithoutPendingTransition()
    {
        var state = NewState(isInside: false);

        var confirmed = state.ConfirmPendingTransition();

        Assert.False(confirmed);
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
