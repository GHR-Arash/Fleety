using Fleety.Domain.Fleet;

namespace Fleety.Domain.Geofences;

public sealed class GeofenceVehicleGroupAssignment
{
    private GeofenceVehicleGroupAssignment()
    {
    }

    public GeofenceVehicleGroupAssignment(GeofenceId geofenceId, VehicleGroupId vehicleGroupId)
    {
        GeofenceId = geofenceId;
        VehicleGroupId = vehicleGroupId;
    }

    public GeofenceId GeofenceId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }
}
