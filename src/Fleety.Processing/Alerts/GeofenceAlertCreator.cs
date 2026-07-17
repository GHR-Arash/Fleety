using Fleety.Application.Alerts;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;

namespace Fleety.Processing.Alerts;

public sealed class GeofenceAlertCreator(
    IAlertRepository alerts,
    IAlertRuleRepository alertRules,
    ILiveTrackingRepository liveTracking,
    IGeofenceRepository geofences,
    IAlertNotificationWriter? notifications = null)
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

            var vehicleGroupId = new VehicleGroupId(vehicle.VehicleGroupId);
            var rules = await alertRules.ListActiveGeofenceRulesForVehicleGroupAsync(
                geofenceEvent.OrganizationId,
                vehicleGroupId,
                cancellationToken);

            foreach (var rule in rules.Where(rule => MatchesEventMode(rule, geofenceEvent)))
            {
                if (await IsSuppressedAsync(rule, geofenceEvent, cancellationToken))
                {
                    continue;
                }

                var alert = new Alert(
                        AlertId.New(),
                        geofenceEvent.OrganizationId,
                        geofenceEvent.VehicleId,
                        vehicleGroupId,
                        AlertSourceTypes.GeofenceEvent,
                        geofenceEvent.Id.Value,
                        geofenceEvent.GeofenceId,
                        geofenceEvent.SourceTelemetryRecordId,
                        CreateTitle(geofenceEvent, geofence.Name, vehicle.PlateNumber),
                        rule.Severity,
                        geofenceEvent.OccurredAt,
                        geofenceEvent.Latitude,
                        geofenceEvent.Longitude,
                        DateTimeOffset.UtcNow,
                        rule.Id);
                await alerts.AddAsync(alert, cancellationToken);
                if (notifications is not null)
                {
                    await notifications.NotifyAlertCreatedAsync(alert, cancellationToken);
                }

                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await alerts.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<bool> IsSuppressedAsync(
        AlertRule rule,
        GeofenceEvent geofenceEvent,
        CancellationToken cancellationToken)
    {
        if (rule.SuppressionWindowSeconds == 0)
        {
            return false;
        }

        return await alerts.ExistsActiveWithinSuppressionWindowAsync(
            geofenceEvent.OrganizationId,
            rule.Id,
            geofenceEvent.VehicleId,
            geofenceEvent.GeofenceId,
            AlertSourceTypes.GeofenceEvent,
            geofenceEvent.OccurredAt.AddSeconds(-rule.SuppressionWindowSeconds),
            geofenceEvent.OccurredAt,
            cancellationToken);
    }

    private static bool MatchesEventMode(AlertRule rule, GeofenceEvent geofenceEvent)
    {
        return rule.GeofenceEventMode == AlertRuleGeofenceEventModes.EnteredOrExited
            || (rule.GeofenceEventMode == AlertRuleGeofenceEventModes.Entered
                && geofenceEvent.EventType == GeofenceEventTypes.Entered)
            || (rule.GeofenceEventMode == AlertRuleGeofenceEventModes.Exited
                && geofenceEvent.EventType == GeofenceEventTypes.Exited);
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
