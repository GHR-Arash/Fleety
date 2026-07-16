namespace Fleety.Application.Geofences;

public interface IGeofenceEventHistoryRepository
{
    Task<IReadOnlyCollection<GeofenceEventHistoryReadModel>> ListAsync(
        GeofenceEventHistoryQuery query,
        CancellationToken cancellationToken);
}
