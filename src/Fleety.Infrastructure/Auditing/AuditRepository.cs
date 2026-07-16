using Fleety.Application.Auditing;
using Fleety.Domain.Auditing;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Auditing;

public sealed class AuditRepository(FleetyDbContext dbContext) : IAuditRepository
{
    public async Task AddAsync(AuditRecord auditRecord, CancellationToken cancellationToken)
    {
        await dbContext.AuditRecords.AddAsync(auditRecord, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AuditRecord>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AuditRecords
            .Where(record => record.OrganizationId == organizationId)
            .OrderByDescending(record => record.OccurredAt)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
