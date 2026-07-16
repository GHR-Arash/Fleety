namespace Fleety.Ingestion.Http;

public enum TelemetryIngestionStatus
{
    Accepted,
    BadRequest,
    Unauthorized,
    Forbidden,
    Conflict,
    Unprocessable
}
