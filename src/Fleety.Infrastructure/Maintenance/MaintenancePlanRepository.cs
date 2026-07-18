using Fleety.Application.Maintenance;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Maintenance;

public sealed class MaintenancePlanRepository(FleetyDbContext dbContext) : IMaintenancePlanRepository
{
    public async Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken)
    {
        await dbContext.MaintenancePlans.AddAsync(maintenancePlan, cancellationToken);
    }

    public Task<MaintenancePlan?> GetByIdAsync(
        OrganizationId organizationId,
        MaintenancePlanId maintenancePlanId,
        CancellationToken cancellationToken)
    {
        return dbContext.MaintenancePlans
            .Include(plan => plan.VehicleGroupAssignments)
            .SingleOrDefaultAsync(
                plan =>
                    plan.OrganizationId == organizationId
                    && plan.Id == maintenancePlanId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.MaintenancePlans
            .Include(plan => plan.VehicleGroupAssignments)
            .Where(plan =>
                plan.OrganizationId == organizationId
                && plan.Status != MaintenancePlanStatuses.Archived)
            .OrderBy(plan => plan.Name)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
