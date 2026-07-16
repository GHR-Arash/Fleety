using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;

namespace Fleety.Application.Trips;

public interface ITripRepository
{
    Task<Trip?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task AddAsync(Trip trip, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
