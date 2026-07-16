using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Telemetry;

public sealed class TelemetryRecord
{
    public const int IdempotencyKeyMaxLength = 160;
    public const int RawPayloadRefMaxLength = 512;
    public const int ValidationStatusMaxLength = 40;

    private TelemetryRecord()
    {
    }

    public TelemetryRecord(
        TelemetryRecordId id,
        OrganizationId organizationId,
        VehicleId vehicleId,
        TrackingDeviceId trackingDeviceId,
        string idempotencyKey,
        DateTimeOffset deviceTimestamp,
        DateTimeOffset receivedAt,
        double latitude,
        double longitude,
        double? accuracyMeters = null,
        double? speedKph = null,
        double? headingDegrees = null,
        double? altitudeMeters = null,
        bool? ignitionOn = null,
        long? odometerMeters = null,
        long? engineHoursSeconds = null,
        string? rawPayloadRef = null,
        string validationStatus = TelemetryValidationStatuses.Accepted)
    {
        if (deviceTimestamp == default)
        {
            throw new ArgumentException("Device timestamp is required.", nameof(deviceTimestamp));
        }

        if (receivedAt == default)
        {
            throw new ArgumentException("Received timestamp is required.", nameof(receivedAt));
        }

        Id = id;
        OrganizationId = organizationId;
        VehicleId = vehicleId;
        TrackingDeviceId = trackingDeviceId;
        IdempotencyKey = TrimRequired(idempotencyKey, IdempotencyKeyMaxLength, nameof(idempotencyKey));
        DeviceTimestamp = deviceTimestamp;
        ReceivedAt = receivedAt;
        Latitude = ValidateLatitude(latitude);
        Longitude = ValidateLongitude(longitude);
        AccuracyMeters = ValidateNonNegative(accuracyMeters, nameof(accuracyMeters));
        SpeedKph = ValidateNonNegative(speedKph, nameof(speedKph));
        HeadingDegrees = ValidateHeading(headingDegrees);
        AltitudeMeters = altitudeMeters;
        IgnitionOn = ignitionOn;
        OdometerMeters = ValidateNonNegative(odometerMeters, nameof(odometerMeters));
        EngineHoursSeconds = ValidateNonNegative(engineHoursSeconds, nameof(engineHoursSeconds));
        RawPayloadRef = TrimOptional(rawPayloadRef, RawPayloadRefMaxLength, nameof(rawPayloadRef));
        ValidationStatus = TrimRequired(validationStatus, ValidationStatusMaxLength, nameof(validationStatus));
    }

    public TelemetryRecordId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public TrackingDeviceId TrackingDeviceId { get; private set; }

    public string IdempotencyKey { get; private set; } = string.Empty;

    public DateTimeOffset DeviceTimestamp { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public double? AccuracyMeters { get; private set; }

    public double? SpeedKph { get; private set; }

    public double? HeadingDegrees { get; private set; }

    public double? AltitudeMeters { get; private set; }

    public bool? IgnitionOn { get; private set; }

    public long? OdometerMeters { get; private set; }

    public long? EngineHoursSeconds { get; private set; }

    public string? RawPayloadRef { get; private set; }

    public string ValidationStatus { get; private set; } = string.Empty;

    private static double ValidateLatitude(double latitude)
    {
        return latitude is < -90 or > 90 || double.IsNaN(latitude)
            ? throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.")
            : latitude;
    }

    private static double ValidateLongitude(double longitude)
    {
        return longitude is < -180 or > 180 || double.IsNaN(longitude)
            ? throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.")
            : longitude;
    }

    private static double? ValidateHeading(double? headingDegrees)
    {
        return headingDegrees is < 0 or >= 360 || double.IsNaN(headingDegrees.GetValueOrDefault())
            ? throw new ArgumentOutOfRangeException(nameof(headingDegrees), "Heading must be 0 through 359.999.")
            : headingDegrees;
    }

    private static double? ValidateNonNegative(double? value, string parameterName)
    {
        return value is < 0 || double.IsNaN(value.GetValueOrDefault())
            ? throw new ArgumentOutOfRangeException(parameterName, $"{parameterName} cannot be negative.")
            : value;
    }

    private static long? ValidateNonNegative(long? value, string parameterName)
    {
        return value is < 0
            ? throw new ArgumentOutOfRangeException(parameterName, $"{parameterName} cannot be negative.")
            : value;
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }

    private static string? TrimOptional(string? value, int maxLength, string parameterName)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: > 0 } && trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }
}
