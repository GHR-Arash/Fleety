using Fleety.Domain.Auditing;
using Fleety.Domain.Identity;

namespace Fleety.Application.Auditing;

public interface IAuditRepository
{
    Task AddAsync(AuditRecord auditRecord, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AuditRecord>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
