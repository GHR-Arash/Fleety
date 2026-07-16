using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Geofences;

public sealed class GeofenceProcessingRepository(FleetyDbContext dbContext) : IGeofenceProcessingRepository
{
    public async Task<IReadOnlyCollection<ActiveGeofenceForProcessing>> ListActiveForVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        var vehicleGroupId = await dbContext.Vehicles
            .Where(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Id == vehicleId
                && vehicle.Status == VehicleStatuses.Active)
            .Select(vehicle => (VehicleGroupId?)vehicle.VehicleGroupId)
            .SingleOrDefaultAsync(cancellationToken);

        if (vehicleGroupId is null)
        {
            return [];
        }

        var rows = await (
            from geofence in dbContext.Geofences
            join assignment in dbContext.GeofenceVehicleGroupAssignments
                on geofence.Id equals assignment.GeofenceId
            where geofence.OrganizationId == organizationId
                  && geofence.Status == GeofenceStatuses.Active
                  && assignment.VehicleGroupId == vehicleGroupId.Value
            orderby geofence.Name
            select geofence)
            .Include(geofence => geofence.PolygonVertices)
            .ToArrayAsync(cancellationToken);

        return rows
            .Select(geofence => new ActiveGeofenceForProcessing(
                geofence.Id,
                geofence.ShapeType,
                geofence.CenterLatitude,
                geofence.CenterLongitude,
                geofence.RadiusMeters,
                geofence.PolygonVertices
                    .OrderBy(vertex => vertex.Sequence)
                    .Select(vertex => new ActiveGeofencePolygonVertex(
                        vertex.Sequence,
                        vertex.Latitude,
                        vertex.Longitude))
                    .ToArray()))
            .ToArray();
    }

    public Task<GeofenceVehicleState?> GetStateAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        CancellationToken cancellationToken)
    {
        return dbContext.GeofenceVehicleStates.SingleOrDefaultAsync(
            state =>
                state.OrganizationId == organizationId
                && state.VehicleId == vehicleId
                && state.GeofenceId == geofenceId,
            cancellationToken);
    }

    public async Task AddStateAsync(GeofenceVehicleState state, CancellationToken cancellationToken)
    {
        await dbContext.GeofenceVehicleStates.AddAsync(state, cancellationToken);
    }

    public async Task AddEventAsync(GeofenceEvent geofenceEvent, CancellationToken cancellationToken)
    {
        await dbContext.GeofenceEvents.AddAsync(geofenceEvent, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
