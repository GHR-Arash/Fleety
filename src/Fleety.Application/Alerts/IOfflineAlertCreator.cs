using Fleety.Domain.Telemetry;

namespace Fleety.Application.Alerts;

public interface IOfflineAlertCreator
{
    /// <summary>
    /// Creates a rule-linked alert when a latest vehicle state has exceeded an offline threshold.
    /// </summary>
    Task CreateAlertAsync(
        LatestVehicleState latestVehicleState,
        DateTimeOffset evaluatedAt,
        CancellationToken cancellationToken);
}

public sealed class NullOfflineAlertCreator : IOfflineAlertCreator
{
    public static NullOfflineAlertCreator Instance { get; } = new();

    private NullOfflineAlertCreator()
    {
    }

    public Task CreateAlertAsync(
        LatestVehicleState latestVehicleState,
        DateTimeOffset evaluatedAt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
