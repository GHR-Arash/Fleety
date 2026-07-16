using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Geofences;

public interface IGeofenceRepository
{
    Task AddAsync(Geofence geofence, CancellationToken cancellationToken);

    Task<Geofence?> GetByIdAsync(
        OrganizationId organizationId,
        GeofenceId geofenceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
