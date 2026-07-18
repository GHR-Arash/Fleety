using Fleety.Domain.Fleet;

namespace Fleety.Domain.Maintenance;

public sealed class MaintenancePlanVehicleGroupAssignment
{
    private MaintenancePlanVehicleGroupAssignment()
    {
    }

    public MaintenancePlanVehicleGroupAssignment(
        MaintenancePlanId maintenancePlanId,
        VehicleGroupId vehicleGroupId)
    {
        MaintenancePlanId = maintenancePlanId;
        VehicleGroupId = vehicleGroupId;
    }

    public MaintenancePlanId MaintenancePlanId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }
}
