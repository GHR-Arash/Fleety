namespace Fleety.Domain.Maintenance;

public static class MaintenancePlanStatuses
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public const string Archived = "Archived";

    public static bool IsSupported(string status) =>
        status is Active or Inactive or Archived;
}
