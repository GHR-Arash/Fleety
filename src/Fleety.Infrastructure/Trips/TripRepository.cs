using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Trips;

public sealed class TripRepository(FleetyDbContext dbContext) : ITripRepository
{
    public Task<Trip?> GetByIdAsync(
        OrganizationId organizationId,
        TripId tripId,
        CancellationToken cancellationToken)
    {
        return dbContext.Trips
            .Include(trip => trip.RoutePoints)
            .SingleOrDefaultAsync(
                trip =>
                    trip.OrganizationId == organizationId
                    && trip.Id == tripId,
                cancellationToken);
    }

    public Task<Trip?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return dbContext.Trips
            .Include(trip => trip.RoutePoints)
            .SingleOrDefaultAsync(
                trip =>
                    trip.OrganizationId == organizationId
                    && trip.VehicleId == vehicleId
                    && trip.EndedAt == null,
                cancellationToken);
    }

    public async Task AddAsync(Trip trip, CancellationToken cancellationToken)
    {
        await dbContext.Trips.AddAsync(trip, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
