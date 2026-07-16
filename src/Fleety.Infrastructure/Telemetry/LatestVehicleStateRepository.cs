using Fleety.Application.Telemetry;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Telemetry;

public sealed class LatestVehicleStateRepository(FleetyDbContext dbContext) : ILatestVehicleStateRepository
{
    public Task<LatestVehicleState?> GetByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return dbContext.LatestVehicleStates.SingleOrDefaultAsync(
            state => state.OrganizationId == organizationId && state.VehicleId == vehicleId,
            cancellationToken);
    }

    public async Task AddAsync(LatestVehicleState latestVehicleState, CancellationToken cancellationToken)
    {
        await dbContext.LatestVehicleStates.AddAsync(latestVehicleState, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LatestVehicleState>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.LatestVehicleStates
            .Where(state => state.OrganizationId == organizationId)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
