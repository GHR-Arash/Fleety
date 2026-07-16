using Fleety.Application.Geofences;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Geofences;

public sealed class GeofenceRepository(FleetyDbContext dbContext) : IGeofenceRepository
{
    public async Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
    {
        await dbContext.Geofences.AddAsync(geofence, cancellationToken);
    }

    public Task<Geofence?> GetByIdAsync(
        OrganizationId organizationId,
        GeofenceId geofenceId,
        CancellationToken cancellationToken)
    {
        return dbContext.Geofences
            .Include(geofence => geofence.VehicleGroupAssignments)
            .SingleOrDefaultAsync(
                geofence =>
                    geofence.OrganizationId == organizationId
                    && geofence.Id == geofenceId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Geofences
            .Include(geofence => geofence.VehicleGroupAssignments)
            .Where(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Status != GeofenceStatuses.Archived)
            .OrderBy(geofence => geofence.Name)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
