using Fleety.Application.Maintenance;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Maintenance;

public sealed class MaintenanceRecordRepository(FleetyDbContext dbContext) : IMaintenanceRecordRepository
{
    public async Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken)
    {
        await dbContext.MaintenanceRecords.AddAsync(maintenanceRecord, cancellationToken);
    }

    public Task<MaintenanceRecord?> GetByIdAsync(
        OrganizationId organizationId,
        MaintenanceRecordId maintenanceRecordId,
        CancellationToken cancellationToken)
    {
        return dbContext.MaintenanceRecords.SingleOrDefaultAsync(
            record =>
                record.OrganizationId == organizationId
                && record.Id == maintenanceRecordId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.MaintenanceRecords
            .Where(record => record.OrganizationId == organizationId)
            .OrderByDescending(record => record.ScheduledAt)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
