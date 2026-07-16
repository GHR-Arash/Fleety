namespace Fleety.Domain.Alerts;

public static class AlertSeverities
{
    public const string Medium = "Medium";
    public const string High = "High";

    public static bool IsSupported(string value) =>
        value is Medium or High;
}
