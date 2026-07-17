namespace Fleety.Domain.Alerts;

public static class AlertRuleTypes
{
    public const string GeofenceEvent = "GeofenceEvent";
    public const string Overspeed = "Overspeed";
    public const string Idle = "Idle";
    public const string Offline = "Offline";

    public static bool IsSupported(string ruleType) =>
        ruleType is GeofenceEvent or Overspeed or Idle or Offline;
}
