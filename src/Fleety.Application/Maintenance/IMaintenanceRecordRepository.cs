using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Maintenance;

public interface IMaintenanceRecordRepository
{
    Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken);

    Task<MaintenanceRecord?> GetByIdAsync(
        OrganizationId organizationId,
        MaintenanceRecordId maintenanceRecordId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
