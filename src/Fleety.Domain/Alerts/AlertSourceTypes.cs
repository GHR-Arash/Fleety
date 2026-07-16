namespace Fleety.Domain.Alerts;

public static class AlertSourceTypes
{
    public const string GeofenceEvent = "GeofenceEvent";

    public static bool IsSupported(string value) =>
        value is GeofenceEvent;
}
