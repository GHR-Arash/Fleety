using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Geofences;

public sealed class GeofenceVehicleState
{
    private GeofenceVehicleState()
    {
    }

    public GeofenceVehicleState(
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        TelemetryRecordId lastTelemetryRecordId,
        DateTimeOffset lastTelemetryAt,
        bool isInside)
    {
        if (lastTelemetryAt == default)
        {
            throw new ArgumentException("Last telemetry timestamp is required.", nameof(lastTelemetryAt));
        }

        OrganizationId = organizationId;
        VehicleId = vehicleId;
        GeofenceId = geofenceId;
        LastTelemetryRecordId = lastTelemetryRecordId;
        LastTelemetryAt = lastTelemetryAt;
        IsInside = isInside;
        PendingIsInside = null;
        PendingTelemetryRecordId = null;
        PendingSince = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public GeofenceId GeofenceId { get; private set; }

    public TelemetryRecordId LastTelemetryRecordId { get; private set; }

    public DateTimeOffset LastTelemetryAt { get; private set; }

    public bool IsInside { get; private set; }

    public bool? PendingIsInside { get; private set; }

    public TelemetryRecordId? PendingTelemetryRecordId { get; private set; }

    public DateTimeOffset? PendingSince { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Records newer telemetry and maintains any pending geofence transition candidate.
    /// </summary>
    public bool ApplyTelemetry(
        TelemetryRecordId telemetryRecordId,
        DateTimeOffset telemetryTimestamp,
        bool observedIsInside)
    {
        if (telemetryTimestamp <= LastTelemetryAt)
        {
            return false;
        }

        LastTelemetryRecordId = telemetryRecordId;
        LastTelemetryAt = telemetryTimestamp;
        if (observedIsInside == IsInside)
        {
            ClearPendingTransition();
        }
        else if (PendingIsInside != observedIsInside)
        {
            PendingIsInside = observedIsInside;
            PendingTelemetryRecordId = telemetryRecordId;
            PendingSince = telemetryTimestamp;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }

    /// <summary>
    /// Checks whether the pending candidate has lasted long enough to confirm.
    /// </summary>
    public bool IsPendingTransitionReady(DateTimeOffset telemetryTimestamp, TimeSpan debounceWindow)
    {
        if (PendingIsInside is null || PendingSince is null)
        {
            return false;
        }

        return telemetryTimestamp - PendingSince.Value >= debounceWindow;
    }

    /// <summary>
    /// Commits the pending candidate as the stable geofence state.
    /// </summary>
    public bool ConfirmPendingTransition()
    {
        if (PendingIsInside is null)
        {
            return false;
        }

        IsInside = PendingIsInside.Value;
        ClearPendingTransition();
        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }

    private void ClearPendingTransition()
    {
        PendingIsInside = null;
        PendingTelemetryRecordId = null;
        PendingSince = null;
    }
}
