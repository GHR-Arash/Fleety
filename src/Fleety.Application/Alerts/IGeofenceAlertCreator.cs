using Fleety.Domain.Geofences;

namespace Fleety.Application.Alerts;

public interface IGeofenceAlertCreator
{
    Task CreateAlertsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken);
}

public sealed class NullGeofenceAlertCreator : IGeofenceAlertCreator
{
    public static NullGeofenceAlertCreator Instance { get; } = new();

    private NullGeofenceAlertCreator()
    {
    }

    public Task CreateAlertsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
