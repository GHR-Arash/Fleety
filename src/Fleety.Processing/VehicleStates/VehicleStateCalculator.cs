using Fleety.Domain.Telemetry;

namespace Fleety.Processing.VehicleStates;

public sealed class VehicleStateCalculator(VehicleStateProcessingOptions options)
{
    public string CalculateStatus(TelemetryRecord telemetryRecord, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        if (now - telemetryRecord.DeviceTimestamp > options.OfflineTimeout)
        {
            return LatestVehicleStateStatuses.Offline;
        }

        if (telemetryRecord.IgnitionOn == false)
        {
            return LatestVehicleStateStatuses.Stopped;
        }

        if (telemetryRecord.IgnitionOn == true && telemetryRecord.SpeedKph.HasValue)
        {
            return telemetryRecord.SpeedKph.Value > options.MovingSpeedThresholdKph
                ? LatestVehicleStateStatuses.Moving
                : LatestVehicleStateStatuses.Idle;
        }

        return LatestVehicleStateStatuses.Unknown;
    }
}
