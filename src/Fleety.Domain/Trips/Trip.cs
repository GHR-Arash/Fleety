using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Trips;

public sealed class Trip
{
    public const int StatusMaxLength = 40;

    private readonly List<TripRoutePoint> routePoints = [];

    private Trip()
    {
    }

    public Trip(
        TripId id,
        TelemetryRecord startTelemetryRecord,
        DriverId? driverId = null)
    {
        ArgumentNullException.ThrowIfNull(startTelemetryRecord);
        ValidateNonEmpty(id.Value, nameof(id));

        Id = id;
        OrganizationId = startTelemetryRecord.OrganizationId;
        VehicleId = startTelemetryRecord.VehicleId;
        DriverId = driverId;
        StartTelemetryRecordId = startTelemetryRecord.Id;
        LastTelemetryRecordId = startTelemetryRecord.Id;
        StartedAt = startTelemetryRecord.DeviceTimestamp;
        LastTelemetryAt = startTelemetryRecord.DeviceTimestamp;
        LastMovementAt = startTelemetryRecord.DeviceTimestamp;
        Status = TripStatuses.Active;

        TryAppendRoutePoint(startTelemetryRecord);
    }

    public TripId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public DriverId? DriverId { get; private set; }

    public TelemetryRecordId StartTelemetryRecordId { get; private set; }

    public TelemetryRecordId? EndTelemetryRecordId { get; private set; }

    public TelemetryRecordId LastTelemetryRecordId { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset LastTelemetryAt { get; private set; }

    public DateTimeOffset LastMovementAt { get; private set; }

    public string Status { get; private set; } = TripStatuses.Active;

    public double DistanceMeters { get; private set; }

    public int RoutePointCount { get; private set; }

    public bool IsActive => Status == TripStatuses.Active && EndedAt is null;

    public IReadOnlyCollection<TripRoutePoint> RoutePoints => routePoints.AsReadOnly();

    /// <summary>
    /// Rebuilds route points and derived trip timing from historical telemetry in the current trip window.
    /// </summary>
    public void RecalculateFromTelemetry(
        IReadOnlyCollection<TelemetryRecord> telemetryRecords,
        double movementSpeedThresholdKph = 5)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecords);

        if (movementSpeedThresholdKph < 0 || double.IsNaN(movementSpeedThresholdKph))
        {
            throw new ArgumentOutOfRangeException(
                nameof(movementSpeedThresholdKph),
                "Movement speed threshold cannot be negative.");
        }

        var windowStart = StartedAt;
        var windowEnd = EndedAt ?? LastTelemetryAt;
        var wasCompleted = Status == TripStatuses.Completed;
        var orderedRecords = telemetryRecords
            .Where(record => record.DeviceTimestamp >= windowStart && record.DeviceTimestamp <= windowEnd)
            .OrderBy(record => record.DeviceTimestamp)
            .ThenBy(record => record.Id.Value)
            .ToArray();

        if (orderedRecords.Length == 0)
        {
            throw new ArgumentException("At least one telemetry record is required to recalculate a trip.", nameof(telemetryRecords));
        }

        foreach (var record in orderedRecords)
        {
            EnsureBelongsToTripVehicle(record);
        }

        routePoints.Clear();
        DistanceMeters = 0;
        RoutePointCount = 0;

        var firstRecord = orderedRecords[0];
        var lastRecord = orderedRecords[^1];
        var lastMovingRecord = orderedRecords.LastOrDefault(IsMoving);

        StartTelemetryRecordId = firstRecord.Id;
        StartedAt = firstRecord.DeviceTimestamp;
        LastTelemetryRecordId = lastRecord.Id;
        LastTelemetryAt = lastRecord.DeviceTimestamp;
        LastMovementAt = lastMovingRecord?.DeviceTimestamp ?? firstRecord.DeviceTimestamp;
        EndTelemetryRecordId = wasCompleted ? lastRecord.Id : null;
        EndedAt = wasCompleted ? lastRecord.DeviceTimestamp : null;
        Status = wasCompleted ? TripStatuses.Completed : TripStatuses.Active;

        foreach (var record in orderedRecords)
        {
            TryAppendRoutePoint(record);
        }

        bool IsMoving(TelemetryRecord telemetryRecord)
        {
            if (telemetryRecord.SpeedKph >= movementSpeedThresholdKph)
            {
                return true;
            }

            return telemetryRecord.IgnitionOn == true
                && telemetryRecord.SpeedKph is > 0;
        }
    }

    public bool ApplyTelemetry(TelemetryRecord telemetryRecord, bool isMoving)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);
        EnsureBelongsToTripVehicle(telemetryRecord);

        if (!IsActive)
        {
            return false;
        }

        if (telemetryRecord.Id == LastTelemetryRecordId || telemetryRecord.DeviceTimestamp <= LastTelemetryAt)
        {
            return false;
        }

        LastTelemetryRecordId = telemetryRecord.Id;
        LastTelemetryAt = telemetryRecord.DeviceTimestamp;
        if (isMoving)
        {
            LastMovementAt = telemetryRecord.DeviceTimestamp;
        }

        TryAppendRoutePoint(telemetryRecord);
        return true;
    }

    public bool End(TelemetryRecord telemetryRecord)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);
        EnsureBelongsToTripVehicle(telemetryRecord);

        if (!IsActive)
        {
            return false;
        }

        if (telemetryRecord.DeviceTimestamp < StartedAt)
        {
            return false;
        }

        EndTelemetryRecordId = telemetryRecord.Id;
        EndedAt = telemetryRecord.DeviceTimestamp;
        LastTelemetryRecordId = telemetryRecord.Id;
        LastTelemetryAt = telemetryRecord.DeviceTimestamp;
        Status = TripStatuses.Completed;

        return true;
    }

    private bool TryAppendRoutePoint(TelemetryRecord telemetryRecord)
    {
        if (!IsCoordinate(telemetryRecord.Longitude, telemetryRecord.Latitude))
        {
            return false;
        }

        if (routePoints.Any(point => point.SourceTelemetryRecordId == telemetryRecord.Id))
        {
            return false;
        }

        if (routePoints.Count > 0)
        {
            var previous = routePoints[^1];
            DistanceMeters += CalculateDistanceMeters(
                previous.Latitude,
                previous.Longitude,
                telemetryRecord.Latitude,
                telemetryRecord.Longitude);
        }

        routePoints.Add(new TripRoutePoint(
            TripRoutePointId.New(),
            Id,
            telemetryRecord,
            routePoints.Count + 1));
        RoutePointCount = routePoints.Count;

        return true;
    }

    private void EnsureBelongsToTripVehicle(TelemetryRecord telemetryRecord)
    {
        if (telemetryRecord.OrganizationId != OrganizationId || telemetryRecord.VehicleId != VehicleId)
        {
            throw new ArgumentException("Telemetry record does not belong to this trip.", nameof(telemetryRecord));
        }
    }

    private static bool IsCoordinate(double longitude, double latitude) =>
        NumberIsFinite(longitude)
        && NumberIsFinite(latitude)
        && longitude is >= -180 and <= 180
        && latitude is >= -90 and <= 90;

    private static bool NumberIsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    private static double CalculateDistanceMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusMeters = 6_371_000;
        var dLat = ToRadians(latitude2 - latitude1);
        var dLon = ToRadians(longitude2 - longitude1);
        var lat1 = ToRadians(latitude1);
        var lat2 = ToRadians(latitude2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusMeters * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;

    private static void ValidateNonEmpty(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("ID cannot be empty.", parameterName);
        }
    }
}
