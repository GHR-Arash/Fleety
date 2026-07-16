namespace Fleety.Domain.Geofences;

public static class GeofenceEventTypes
{
    public const string Entered = "GeofenceEntered";
    public const string Exited = "GeofenceExited";

    public static bool IsSupported(string eventType) =>
        eventType is Entered or Exited;
}
