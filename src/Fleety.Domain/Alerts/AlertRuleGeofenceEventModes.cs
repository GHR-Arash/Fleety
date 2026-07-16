namespace Fleety.Domain.Alerts;

public static class AlertRuleGeofenceEventModes
{
    public const string Entered = "Entered";
    public const string Exited = "Exited";
    public const string EnteredOrExited = "EnteredOrExited";

    public static bool IsSupported(string mode) =>
        mode is Entered or Exited or EnteredOrExited;
}
