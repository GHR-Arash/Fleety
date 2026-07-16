namespace Fleety.Ingestion.Http;

public sealed record TelemetryIngestionResult(
    TelemetryIngestionStatus Status,
    string? Message = null)
{
    public static TelemetryIngestionResult Accepted() => new(TelemetryIngestionStatus.Accepted);

    public static TelemetryIngestionResult BadRequest(string message) =>
        new(TelemetryIngestionStatus.BadRequest, message);

    public static TelemetryIngestionResult Unauthorized(string message) =>
        new(TelemetryIngestionStatus.Unauthorized, message);

    public static TelemetryIngestionResult Forbidden(string message) =>
        new(TelemetryIngestionStatus.Forbidden, message);

    public static TelemetryIngestionResult Conflict(string message) =>
        new(TelemetryIngestionStatus.Conflict, message);

    public static TelemetryIngestionResult Unprocessable(string message) =>
        new(TelemetryIngestionStatus.Unprocessable, message);
}
