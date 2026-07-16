using Fleety.Domain.Fleet;

namespace Fleety.Domain.Alerts;

public sealed class AlertRuleVehicleGroupAssignment
{
    private AlertRuleVehicleGroupAssignment()
    {
    }

    public AlertRuleVehicleGroupAssignment(AlertRuleId alertRuleId, VehicleGroupId vehicleGroupId)
    {
        AlertRuleId = alertRuleId;
        VehicleGroupId = vehicleGroupId;
    }

    public AlertRuleId AlertRuleId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }
}
