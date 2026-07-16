namespace Fleety.Ingestion.Contracts;

public static class TelemetryIngestionDefaults
{
    public const string HttpTelemetryRoute = "/api/ingestion/http/telemetry";
    public const string DeviceKeyAuthenticationScheme = "DeviceKey";
    public const string IdempotencyKeyHeaderName = "Idempotency-Key";
}
