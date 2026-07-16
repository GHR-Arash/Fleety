namespace Fleety.Ingestion.Http;

public sealed class HttpTelemetryValidator(TelemetryValidationOptions? options = null)
{
    private readonly TelemetryValidationOptions options = options ?? new TelemetryValidationOptions();

    public TelemetryIngestionResult? Validate(
        HttpTelemetryRequest request,
        string? idempotencyKey,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return TelemetryIngestionResult.BadRequest("Idempotency-Key header is required.");
        }

        if (string.IsNullOrWhiteSpace(request.DeviceId))
        {
            return TelemetryIngestionResult.BadRequest("Device ID is required.");
        }

        if (request.Timestamp is null)
        {
            return TelemetryIngestionResult.BadRequest("Device timestamp is required.");
        }

        if (request.Latitude is null || request.Longitude is null)
        {
            return TelemetryIngestionResult.BadRequest("Latitude and longitude are required.");
        }

        if (request.SpeedKph is < 0)
        {
            return TelemetryIngestionResult.BadRequest("Speed cannot be negative.");
        }

        if (request.AccuracyMeters is < 0)
        {
            return TelemetryIngestionResult.BadRequest("Accuracy cannot be negative.");
        }

        if (request.OdometerMeters is < 0)
        {
            return TelemetryIngestionResult.BadRequest("Odometer cannot be negative.");
        }

        if (request.EngineHoursSeconds is < 0)
        {
            return TelemetryIngestionResult.BadRequest("Engine hours cannot be negative.");
        }

        if (request.Latitude is < -90 or > 90)
        {
            return TelemetryIngestionResult.Unprocessable("Latitude must be between -90 and 90.");
        }

        if (request.Longitude is < -180 or > 180)
        {
            return TelemetryIngestionResult.Unprocessable("Longitude must be between -180 and 180.");
        }

        if (request.HeadingDegrees is < 0 or >= 360)
        {
            return TelemetryIngestionResult.Unprocessable("Heading must be 0 through 359.999.");
        }

        if (request.Timestamp.Value > now.Add(options.FutureTimestampTolerance))
        {
            return TelemetryIngestionResult.Unprocessable("Device timestamp is too far in the future.");
        }

        return null;
    }
}
