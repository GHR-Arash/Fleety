using Fleety.Application.Alerts;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;

namespace Fleety.Processing.Alerts;

public sealed class IdleAlertCreator(
    IAlertRepository alerts,
    IAlertRuleRepository alertRules,
    ILiveTrackingRepository liveTracking,
    IAlertNotificationWriter? notifications = null)
    : IIdleAlertCreator
{
    public async Task CreateAlertAsync(
        TelemetryRecord telemetryRecord,
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);
        ArgumentNullException.ThrowIfNull(latestVehicleState);

        if (latestVehicleState.LastTelemetryRecordId != telemetryRecord.Id
            || latestVehicleState.Status != LatestVehicleStateStatuses.Idle)
        {
            return;
        }

        if (await alerts.ExistsBySourceAsync(
                telemetryRecord.OrganizationId,
                AlertSourceTypes.TelemetryIdle,
                telemetryRecord.Id.Value,
                cancellationToken))
        {
            return;
        }

        var vehicle = await liveTracking.GetVehicleAsync(
            telemetryRecord.OrganizationId.Value,
            telemetryRecord.VehicleId.Value,
            cancellationToken);
        if (vehicle is null)
        {
            throw new InvalidOperationException("Live vehicle was not found for idle alert creation.");
        }

        var vehicleGroupId = new VehicleGroupId(vehicle.VehicleGroupId);
        var rules = await alertRules.ListActiveIdleRulesForVehicleGroupAsync(
            telemetryRecord.OrganizationId,
            vehicleGroupId,
            cancellationToken);

        var idleDurationSeconds = IdleDurationSeconds(latestVehicleState, telemetryRecord);
        foreach (var rule in rules.Where(rule =>
            rule.IdleThresholdSeconds is not null
            && idleDurationSeconds >= rule.IdleThresholdSeconds.Value))
        {
            if (await IsSuppressedAsync(rule, telemetryRecord, cancellationToken))
            {
                continue;
            }

            var alert = new Alert(
                    AlertId.New(),
                    telemetryRecord.OrganizationId,
                    telemetryRecord.VehicleId,
                    vehicleGroupId,
                    AlertSourceTypes.TelemetryIdle,
                    telemetryRecord.Id.Value,
                    geofenceId: null,
                    telemetryRecord.Id,
                    CreateTitle(vehicle.PlateNumber, rule.IdleThresholdSeconds!.Value),
                    rule.Severity,
                    telemetryRecord.DeviceTimestamp,
                    telemetryRecord.Latitude,
                    telemetryRecord.Longitude,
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
        TelemetryRecord telemetryRecord,
        CancellationToken cancellationToken)
    {
        if (rule.SuppressionWindowSeconds == 0)
        {
            return false;
        }

        return await alerts.ExistsActiveWithinSuppressionWindowAsync(
            telemetryRecord.OrganizationId,
            rule.Id,
            telemetryRecord.VehicleId,
            geofenceId: null,
            AlertSourceTypes.TelemetryIdle,
            telemetryRecord.DeviceTimestamp.AddSeconds(-rule.SuppressionWindowSeconds),
            telemetryRecord.DeviceTimestamp,
            cancellationToken);
    }

    private static double IdleDurationSeconds(
        LatestVehicleState latestVehicleState,
        TelemetryRecord telemetryRecord) =>
        Math.Max(0, (telemetryRecord.DeviceTimestamp - latestVehicleState.StatusChangedAt).TotalSeconds);

    private static string CreateTitle(string plateNumber, int thresholdSeconds) =>
        $"{plateNumber} idled for at least {FormatDuration(thresholdSeconds)}";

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
