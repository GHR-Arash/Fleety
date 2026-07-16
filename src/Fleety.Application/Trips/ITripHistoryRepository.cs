namespace Fleety.Application.Trips;

public interface ITripHistoryRepository
{
    Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
        TripHistoryListQuery query,
        CancellationToken cancellationToken);

    Task<TripHistoryReadModel?> GetAsync(
        Guid organizationId,
        Guid tripId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
        Guid organizationId,
        Guid tripId,
        CancellationToken cancellationToken);
}
