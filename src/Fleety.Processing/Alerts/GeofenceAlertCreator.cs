using Fleety.Application.Alerts;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Geofences;

namespace Fleety.Processing.Alerts;

public sealed class GeofenceAlertCreator(
    IAlertRepository alerts,
    ILiveTrackingRepository liveTracking,
    IGeofenceRepository geofences)
    : IGeofenceAlertCreator
{
    public async Task CreateAlertsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0)
        {
            return;
        }

        var hasChanges = false;
        foreach (var geofenceEvent in events)
        {
            if (await alerts.ExistsBySourceAsync(
                    geofenceEvent.OrganizationId,
                    AlertSourceTypes.GeofenceEvent,
                    geofenceEvent.Id.Value,
                    cancellationToken))
            {
                continue;
            }

            var vehicle = await liveTracking.GetVehicleAsync(
                geofenceEvent.OrganizationId.Value,
                geofenceEvent.VehicleId.Value,
                cancellationToken);
            if (vehicle is null)
            {
                throw new InvalidOperationException("Live vehicle was not found for geofence alert creation.");
            }

            var geofence = await geofences.GetByIdAsync(
                geofenceEvent.OrganizationId,
                geofenceEvent.GeofenceId,
                cancellationToken);
            if (geofence is null)
            {
                throw new InvalidOperationException("Geofence was not found for geofence alert creation.");
            }

            await alerts.AddAsync(
                new Alert(
                    AlertId.New(),
                    geofenceEvent.OrganizationId,
                    geofenceEvent.VehicleId,
                    new(vehicle.VehicleGroupId),
                    AlertSourceTypes.GeofenceEvent,
                    geofenceEvent.Id.Value,
                    geofenceEvent.GeofenceId,
                    geofenceEvent.SourceTelemetryRecordId,
                    CreateTitle(geofenceEvent, geofence.Name, vehicle.PlateNumber),
                    AlertSeverities.Medium,
                    geofenceEvent.OccurredAt,
                    geofenceEvent.Latitude,
                    geofenceEvent.Longitude,
                    DateTimeOffset.UtcNow),
                cancellationToken);
            hasChanges = true;
        }

        if (hasChanges)
        {
            await alerts.SaveChangesAsync(cancellationToken);
        }
    }

    private static string CreateTitle(
        GeofenceEvent geofenceEvent,
        string geofenceName,
        string plateNumber)
    {
        var action = geofenceEvent.EventType == GeofenceEventTypes.Entered
            ? "entered"
            : geofenceEvent.EventType == GeofenceEventTypes.Exited
                ? "exited"
                : geofenceEvent.EventType;

        return $"{plateNumber} {action} {geofenceName}";
    }
}
