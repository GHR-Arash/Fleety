using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;

namespace Fleety.Processing.Trips;

public sealed class TripProcessor(
    ITripRepository trips,
    TripProcessingOptions options)
    : ITripProcessor
{
    public async Task<Trip?> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        DriverId? driverId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        var activeTrip = await trips.GetActiveByVehicleAsync(
            telemetryRecord.OrganizationId,
            telemetryRecord.VehicleId,
            cancellationToken);
        var isMoving = IsMoving(telemetryRecord);

        if (activeTrip is null)
        {
            if (!isMoving)
            {
                return null;
            }

            activeTrip = new Trip(TripId.New(), telemetryRecord, driverId);
            await trips.AddAsync(activeTrip, cancellationToken);
            await trips.SaveChangesAsync(cancellationToken);
            return activeTrip;
        }

        if (!activeTrip.ApplyTelemetry(telemetryRecord, isMoving))
        {
            return activeTrip;
        }

        if (!isMoving && telemetryRecord.DeviceTimestamp - activeTrip.LastMovementAt >= options.StopDuration)
        {
            activeTrip.End(telemetryRecord);
        }

        await trips.SaveChangesAsync(cancellationToken);
        return activeTrip;
    }

    private bool IsMoving(TelemetryRecord telemetryRecord)
    {
        if (telemetryRecord.SpeedKph >= options.MovementSpeedThresholdKph)
        {
            return true;
        }

        return telemetryRecord.IgnitionOn == true
            && telemetryRecord.SpeedKph is > 0;
    }
}
