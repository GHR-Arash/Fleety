namespace Fleety.Web.Realtime;

public static class LiveTrackingGroups
{
    public static string Organization(Guid organizationId) => $"org:{organizationId}";

    public static string VehicleGroup(Guid organizationId, Guid vehicleGroupId) =>
        $"org:{organizationId}:group:{vehicleGroupId}";

    public static string Vehicle(Guid organizationId, Guid vehicleId) =>
        $"org:{organizationId}:vehicle:{vehicleId}";
}
