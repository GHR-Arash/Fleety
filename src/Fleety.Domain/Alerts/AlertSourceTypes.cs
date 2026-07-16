namespace Fleety.Domain.Alerts;

public static class AlertSourceTypes
{
    public const string GeofenceEvent = "GeofenceEvent";
    public const string TelemetryOverspeed = "TelemetryOverspeed";

    public static bool IsSupported(string value) =>
        value is GeofenceEvent or TelemetryOverspeed;
}
