namespace Fleety.Domain.Alerts;

public static class AlertRuleTypes
{
    public const string GeofenceEvent = "GeofenceEvent";

    public static bool IsSupported(string ruleType) =>
        ruleType is GeofenceEvent;
}
