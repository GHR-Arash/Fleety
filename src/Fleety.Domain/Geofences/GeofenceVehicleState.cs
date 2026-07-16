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
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public GeofenceId GeofenceId { get; private set; }

    public TelemetryRecordId LastTelemetryRecordId { get; private set; }

    public DateTimeOffset LastTelemetryAt { get; private set; }

    public bool IsInside { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool ApplyTelemetry(
        TelemetryRecordId telemetryRecordId,
        DateTimeOffset telemetryTimestamp,
        bool isInside)
    {
        if (telemetryTimestamp <= LastTelemetryAt)
        {
            return false;
        }

        LastTelemetryRecordId = telemetryRecordId;
        LastTelemetryAt = telemetryTimestamp;
        IsInside = isInside;
        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }
}
