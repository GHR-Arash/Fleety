namespace Fleety.Domain.Telemetry;

public readonly record struct TelemetryRecordId(Guid Value)
{
    public static TelemetryRecordId New() => new(Guid.NewGuid());
}
