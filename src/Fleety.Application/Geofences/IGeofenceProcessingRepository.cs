using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Geofences;

public interface IGeofenceProcessingRepository
{
    Task<IReadOnlyCollection<ActiveGeofenceForProcessing>> ListActiveForVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task<GeofenceVehicleState?> GetStateAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        CancellationToken cancellationToken);

    Task AddStateAsync(GeofenceVehicleState state, CancellationToken cancellationToken);

    Task AddEventAsync(GeofenceEvent geofenceEvent, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
