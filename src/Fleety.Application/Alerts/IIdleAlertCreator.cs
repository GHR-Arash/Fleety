using Fleety.Domain.Telemetry;

namespace Fleety.Application.Alerts;

public interface IIdleAlertCreator
{
    Task CreateAlertAsync(
        TelemetryRecord telemetryRecord,
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken);
}

public sealed class NullIdleAlertCreator : IIdleAlertCreator
{
    public static NullIdleAlertCreator Instance { get; } = new();

    private NullIdleAlertCreator()
    {
    }

    public Task CreateAlertAsync(
        TelemetryRecord telemetryRecord,
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
