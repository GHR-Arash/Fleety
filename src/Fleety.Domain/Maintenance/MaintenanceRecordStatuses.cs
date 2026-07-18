namespace Fleety.Domain.Maintenance;

public static class MaintenanceRecordStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static bool IsSupported(string status) =>
        status is Scheduled or Completed or Cancelled;
}
