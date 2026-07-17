using Fleety.Application.Alerts;
using Fleety.Application.Telemetry;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Processing.VehicleStates;

public sealed class LatestVehicleStateProcessor(
    ILatestVehicleStateRepository latestVehicleStates,
    VehicleStateCalculator calculator,
    VehicleStateProcessingOptions options,
    IOfflineAlertCreator? offlineAlerts = null)
    : ILatestVehicleStateProcessor
{
    private readonly IOfflineAlertCreator offlineAlerts = offlineAlerts ?? NullOfflineAlertCreator.Instance;

    public async Task<LatestVehicleState> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        var now = DateTimeOffset.UtcNow;
        var status = calculator.CalculateStatus(telemetryRecord, now);
        var state = await latestVehicleStates.GetByVehicleAsync(
            telemetryRecord.OrganizationId,
            telemetryRecord.VehicleId,
            cancellationToken);

        if (state is null)
        {
            state = new LatestVehicleState(telemetryRecord, status, now);
            await latestVehicleStates.AddAsync(state, cancellationToken);
        }
        else
        {
            state.ApplyTelemetry(telemetryRecord, status, now);
        }

        await latestVehicleStates.SaveChangesAsync(cancellationToken);
        return state;
    }

    public async Task<int> EvaluateOfflineAsync(
        OrganizationId organizationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var states = await latestVehicleStates.ListByOrganizationAsync(organizationId, cancellationToken);
        var changed = 0;
        var alertCandidates = new List<LatestVehicleState>();

        foreach (var state in states)
        {
            if (now - state.DeviceTimestamp <= options.OfflineTimeout)
            {
                continue;
            }

            if (state.MarkOffline(now))
            {
                changed++;
            }

            alertCandidates.Add(state);
        }

        if (changed > 0)
        {
            await latestVehicleStates.SaveChangesAsync(cancellationToken);
        }

        foreach (var state in alertCandidates)
        {
            await offlineAlerts.CreateAlertAsync(state, now, cancellationToken);
        }

        return changed;
    }
}
