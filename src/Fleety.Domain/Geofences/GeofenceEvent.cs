using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Geofences;

public sealed class GeofenceEvent
{
    public const int EventTypeMaxLength = 80;

    private GeofenceEvent()
    {
    }

    public GeofenceEvent(
        GeofenceEventId id,
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        TelemetryRecordId sourceTelemetryRecordId,
        string eventType,
        DateTimeOffset occurredAt,
        double latitude,
        double longitude)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Event ID cannot be empty.", nameof(id));
        }

        if (!GeofenceEventTypes.IsSupported(eventType))
        {
            throw new ArgumentException("Geofence event type is not supported.", nameof(eventType));
        }

        if (occurredAt == default)
        {
            throw new ArgumentException("Event timestamp is required.", nameof(occurredAt));
        }

        Id = id;
        OrganizationId = organizationId;
        VehicleId = vehicleId;
        GeofenceId = geofenceId;
        SourceTelemetryRecordId = sourceTelemetryRecordId;
        EventType = eventType;
        OccurredAt = occurredAt;
        Latitude = ValidateLatitude(latitude);
        Longitude = ValidateLongitude(longitude);
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public GeofenceEventId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public GeofenceId GeofenceId { get; private set; }

    public TelemetryRecordId SourceTelemetryRecordId { get; private set; }

    public string EventType { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private static double ValidateLatitude(double value)
    {
        if (!double.IsFinite(value) || value is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Latitude must be between -90 and 90.");
        }

        return value;
    }

    private static double ValidateLongitude(double value)
    {
        if (!double.IsFinite(value) || value is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Longitude must be between -180 and 180.");
        }

        return value;
    }
}
