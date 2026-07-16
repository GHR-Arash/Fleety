using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class DriverRepository(FleetyDbContext dbContext) : IDriverRepository
{
    public async Task AddAsync(Driver driver, CancellationToken cancellationToken)
    {
        await dbContext.Drivers.AddAsync(driver, cancellationToken);
    }

    public Task<Driver?> GetByIdAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken)
    {
        return dbContext.Drivers.SingleOrDefaultAsync(
            driver =>
                driver.OrganizationId == organizationId
                && driver.Id == driverId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Drivers
            .Where(driver =>
                driver.OrganizationId == organizationId
                && driver.Status != DriverStatuses.Archived)
            .OrderBy(driver => driver.DisplayName)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
