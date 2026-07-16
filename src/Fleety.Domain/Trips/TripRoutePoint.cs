using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Trips;

public sealed class TripRoutePoint
{
    private TripRoutePoint()
    {
    }

    public TripRoutePoint(
        TripRoutePointId id,
        TripId tripId,
        TelemetryRecord telemetryRecord,
        int sequence)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        if (sequence < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence), "Route point sequence must be positive.");
        }

        Id = id;
        TripId = tripId;
        SourceTelemetryRecordId = telemetryRecord.Id;
        Timestamp = telemetryRecord.DeviceTimestamp;
        Latitude = telemetryRecord.Latitude;
        Longitude = telemetryRecord.Longitude;
        SpeedKph = telemetryRecord.SpeedKph;
        HeadingDegrees = telemetryRecord.HeadingDegrees;
        Sequence = sequence;
    }

    public TripRoutePointId Id { get; private set; }

    public TripId TripId { get; private set; }

    public TelemetryRecordId SourceTelemetryRecordId { get; private set; }

    public DateTimeOffset Timestamp { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public double? SpeedKph { get; private set; }

    public double? HeadingDegrees { get; private set; }

    public int Sequence { get; private set; }
}
