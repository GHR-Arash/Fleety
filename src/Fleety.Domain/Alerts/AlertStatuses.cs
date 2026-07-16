namespace Fleety.Domain.Alerts;

public static class AlertStatuses
{
    public const string Open = "Open";
    public const string Acknowledged = "Acknowledged";
    public const string Resolved = "Resolved";

    public static bool IsSupported(string value) =>
        value is Open or Acknowledged or Resolved;
}
