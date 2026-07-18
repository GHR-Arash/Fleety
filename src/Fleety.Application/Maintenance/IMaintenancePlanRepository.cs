using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Maintenance;

public interface IMaintenancePlanRepository
{
    Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken);

    Task<MaintenancePlan?> GetByIdAsync(
        OrganizationId organizationId,
        MaintenancePlanId maintenancePlanId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
