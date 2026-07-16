namespace Fleety.Domain.Geofences;

public static class GeofenceStatuses
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public const string Archived = "Archived";

    public static bool IsSupported(string status) =>
        status is Active or Inactive or Archived;
}
