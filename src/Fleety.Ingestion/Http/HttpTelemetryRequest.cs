using System.Text.Json;

namespace Fleety.Ingestion.Http;

public sealed record HttpTelemetryRequest(
    string? DeviceId,
    DateTimeOffset? Timestamp,
    double? Latitude,
    double? Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    double? AltitudeMeters,
    double? AccuracyMeters,
    bool? IgnitionOn,
    long? OdometerMeters,
    long? EngineHoursSeconds,
    double? BatteryPercent,
    JsonElement? Sensors);
