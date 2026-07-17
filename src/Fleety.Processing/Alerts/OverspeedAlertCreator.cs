using Fleety.Application.Alerts;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;

namespace Fleety.Processing.Alerts;

public sealed class OverspeedAlertCreator(
    IAlertRepository alerts,
    IAlertRuleRepository alertRules,
    ILiveTrackingRepository liveTracking,
    IAlertNotificationWriter? notifications = null)
    : IOverspeedAlertCreator
{
    public async Task CreateAlertAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        if (telemetryRecord.SpeedKph is null)
        {
            return;
        }

        if (await alerts.ExistsBySourceAsync(
                telemetryRecord.OrganizationId,
                AlertSourceTypes.TelemetryOverspeed,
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
            throw new InvalidOperationException("Live vehicle was not found for overspeed alert creation.");
        }

        var vehicleGroupId = new VehicleGroupId(vehicle.VehicleGroupId);
        var rules = await alertRules.ListActiveOverspeedRulesForVehicleGroupAsync(
            telemetryRecord.OrganizationId,
            vehicleGroupId,
            cancellationToken);

        foreach (var rule in rules.Where(rule => telemetryRecord.SpeedKph > rule.SpeedThresholdKph))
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
                    AlertSourceTypes.TelemetryOverspeed,
                    telemetryRecord.Id.Value,
                    geofenceId: null,
                    telemetryRecord.Id,
                    CreateTitle(vehicle.PlateNumber, telemetryRecord.SpeedKph.Value, rule.SpeedThresholdKph!.Value),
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
            AlertSourceTypes.TelemetryOverspeed,
            telemetryRecord.DeviceTimestamp.AddSeconds(-rule.SuppressionWindowSeconds),
            telemetryRecord.DeviceTimestamp,
            cancellationToken);
    }

    private static string CreateTitle(string plateNumber, double speedKph, double thresholdKph) =>
        $"{plateNumber} exceeded {thresholdKph:0.#} kph ({speedKph:0.#} kph)";
}
