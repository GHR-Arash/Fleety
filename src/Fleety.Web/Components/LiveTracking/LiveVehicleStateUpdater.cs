using Fleety.Application.LiveTracking;

namespace Fleety.Web.Components.LiveTracking;

public static class LiveVehicleStateUpdater
{
    public static bool Apply(
        IList<LiveVehicleSummaryDto> vehicles,
        VehicleStateUpdated update)
    {
        var index = -1;
        for (var i = 0; i < vehicles.Count; i++)
        {
            if (vehicles[i].VehicleId == update.VehicleId)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return false;
        }

        var current = vehicles[index];
        vehicles[index] = current with
        {
            VehicleGroupId = update.VehicleGroupId,
            Status = update.Status,
            Latitude = update.Latitude,
            Longitude = update.Longitude,
            SpeedKph = update.SpeedKph,
            HeadingDegrees = update.HeadingDegrees,
            IgnitionOn = update.IgnitionOn,
            DeviceTimestamp = update.DeviceTimestamp,
            ReceivedAt = update.ReceivedAt,
            UpdatedAt = update.UpdatedAt,
            IsStale = update.IsStale
        };

        return true;
    }
}
