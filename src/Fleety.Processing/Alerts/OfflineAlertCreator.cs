using Fleety.Application.Alerts;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;

namespace Fleety.Processing.Alerts;

public sealed class OfflineAlertCreator(
    IAlertRepository alerts,
    IAlertRuleRepository alertRules,
    ILiveTrackingRepository liveTracking,
    IAlertNotificationWriter? notifications = null)
    : IOfflineAlertCreator
{
    public async Task CreateAlertAsync(
        LatestVehicleState latestVehicleState,
        DateTimeOffset evaluatedAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(latestVehicleState);

        if (await alerts.ExistsBySourceAsync(
                latestVehicleState.OrganizationId,
                AlertSourceTypes.TelemetryOffline,
                latestVehicleState.LastTelemetryRecordId.Value,
                cancellationToken))
        {
            return;
        }

        var vehicle = await liveTracking.GetVehicleAsync(
            latestVehicleState.OrganizationId.Value,
            latestVehicleState.VehicleId.Value,
            cancellationToken);
        if (vehicle is null)
        {
            throw new InvalidOperationException("Live vehicle was not found for offline alert creation.");
        }

        var vehicleGroupId = new VehicleGroupId(vehicle.VehicleGroupId);
        var rules = await alertRules.ListActiveOfflineRulesForVehicleGroupAsync(
            latestVehicleState.OrganizationId,
            vehicleGroupId,
            cancellationToken);

        var offlineDurationSeconds = OfflineDurationSeconds(latestVehicleState, evaluatedAt);
        foreach (var rule in rules.Where(rule =>
            rule.OfflineThresholdSeconds is not null
            && offlineDurationSeconds >= rule.OfflineThresholdSeconds.Value))
        {
            var occurredAt = latestVehicleState.DeviceTimestamp.AddSeconds(rule.OfflineThresholdSeconds!.Value);
            if (await IsSuppressedAsync(rule, latestVehicleState, occurredAt, cancellationToken))
            {
                continue;
            }

            var alert = new Alert(
                    AlertId.New(),
                    latestVehicleState.OrganizationId,
                    latestVehicleState.VehicleId,
                    vehicleGroupId,
                    AlertSourceTypes.TelemetryOffline,
                    latestVehicleState.LastTelemetryRecordId.Value,
                    geofenceId: null,
                    latestVehicleState.LastTelemetryRecordId,
                    CreateTitle(vehicle.PlateNumber, rule.OfflineThresholdSeconds.Value),
                    rule.Severity,
                    occurredAt,
                    latestVehicleState.Latitude,
                    latestVehicleState.Longitude,
                    DateTimeOffset.UtcNow,
                    rule.Id);
            await alerts.AddAsync(alert, cancellationToken);
            if (notifications is not null)
            {
                await notifications.NotifyAlertCreatedAsync(alert, cancellationToken);
            }

            await alerts.SaveChangesAsync(cancellationToken);
            return;
        }
    }

    private async Task<bool> IsSuppressedAsync(
        AlertRule rule,
        LatestVehicleState latestVehicleState,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken)
    {
        if (rule.SuppressionWindowSeconds == 0)
        {
            return false;
        }

        return await alerts.ExistsActiveWithinSuppressionWindowAsync(
            latestVehicleState.OrganizationId,
            rule.Id,
            latestVehicleState.VehicleId,
            geofenceId: null,
            AlertSourceTypes.TelemetryOffline,
            occurredAt.AddSeconds(-rule.SuppressionWindowSeconds),
            occurredAt,
            cancellationToken);
    }

    private static double OfflineDurationSeconds(LatestVehicleState latestVehicleState, DateTimeOffset evaluatedAt) =>
        Math.Max(0, (evaluatedAt - latestVehicleState.DeviceTimestamp).TotalSeconds);

    private static string CreateTitle(string plateNumber, int thresholdSeconds) =>
        $"{plateNumber} has been offline for at least {FormatDuration(thresholdSeconds)}";

    private static string FormatDuration(int seconds)
    {
        if (seconds % 3600 == 0)
        {
            return $"{seconds / 3600}h";
        }

        if (seconds % 60 == 0)
        {
            return $"{seconds / 60}m";
        }

        return $"{seconds}s";
    }
}
