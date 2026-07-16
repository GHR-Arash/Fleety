using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class VehicleGroupRepository(FleetyDbContext dbContext) : IVehicleGroupRepository
{
    public Task<bool> ExistsByNameAsync(
        OrganizationId organizationId,
        string name,
        VehicleGroupId? excludedVehicleGroupId,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.Trim().ToLower();

        return dbContext.VehicleGroups.AnyAsync(
            vehicleGroup =>
                vehicleGroup.OrganizationId == organizationId
                && vehicleGroup.Name.ToLower() == normalizedName
                && (excludedVehicleGroupId == null || vehicleGroup.Id != excludedVehicleGroupId),
            cancellationToken);
    }

    public Task<VehicleGroup?> GetByIdAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken)
    {
        return dbContext.VehicleGroups.SingleOrDefaultAsync(
            vehicleGroup =>
                vehicleGroup.OrganizationId == organizationId
                && vehicleGroup.Id == vehicleGroupId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.VehicleGroups
            .Where(vehicleGroup => vehicleGroup.OrganizationId == organizationId)
            .OrderBy(vehicleGroup => vehicleGroup.Name)
            .ToArrayAsync(cancellationToken);
    }

    public async Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
    {
        await dbContext.VehicleGroups.AddAsync(vehicleGroup, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
