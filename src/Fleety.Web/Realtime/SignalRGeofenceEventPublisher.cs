using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.SignalR;

namespace Fleety.Web.Realtime;

public sealed class SignalRGeofenceEventPublisher(
    IHubContext<LiveTrackingHub> hubContext,
    ILiveTrackingRepository liveTracking,
    IGeofenceRepository geofences)
    : IGeofenceEventPublisher
{
    public async Task PublishGeofenceEventsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken)
    {
        foreach (var geofenceEvent in events)
        {
            await PublishGeofenceEventAsync(geofenceEvent, cancellationToken);
        }
    }

    private async Task PublishGeofenceEventAsync(
        GeofenceEvent geofenceEvent,
        CancellationToken cancellationToken)
    {
        var vehicle = await liveTracking.GetVehicleAsync(
            geofenceEvent.OrganizationId.Value,
            geofenceEvent.VehicleId.Value,
            cancellationToken);
        if (vehicle is null)
        {
            throw new InvalidOperationException("Live vehicle was not found for geofence event publishing.");
        }

        var geofence = await geofences.GetByIdAsync(
            new OrganizationId(geofenceEvent.OrganizationId.Value),
            geofenceEvent.GeofenceId,
            cancellationToken);
        if (geofence is null)
        {
            throw new InvalidOperationException("Geofence was not found for geofence event publishing.");
        }

        var message = new GeofenceEventOccurred(
            geofenceEvent.Id.Value,
            geofenceEvent.OrganizationId.Value,
            geofenceEvent.VehicleId.Value,
            vehicle.VehicleGroupId,
            vehicle.PlateNumber,
            geofenceEvent.GeofenceId.Value,
            geofence.Name,
            geofence.Category,
            geofenceEvent.EventType,
            geofenceEvent.OccurredAt,
            geofenceEvent.SourceTelemetryRecordId.Value,
            geofenceEvent.Latitude,
            geofenceEvent.Longitude);

        await hubContext.Clients.Groups(
                LiveTrackingGroups.Organization(message.OrganizationId),
                LiveTrackingGroups.VehicleGroup(message.OrganizationId, message.VehicleGroupId),
                LiveTrackingGroups.Vehicle(message.OrganizationId, message.VehicleId))
            .SendAsync("GeofenceEventOccurred", message, cancellationToken);
    }
}
