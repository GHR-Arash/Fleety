namespace Fleety.Application.LiveTracking;

public interface ILiveTrackingRepository
{
    Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(
        LiveVehicleQuery query,
        CancellationToken cancellationToken);

    Task<LiveVehicleReadModel?> GetVehicleAsync(
        Guid organizationId,
        Guid vehicleId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(
        LiveVehicleTrailQuery query,
        CancellationToken cancellationToken);
}
