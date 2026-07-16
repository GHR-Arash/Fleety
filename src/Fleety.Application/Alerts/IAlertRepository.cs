using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertRepository
{
    Task AddAsync(Alert alert, CancellationToken cancellationToken);

    Task<Alert?> GetByIdAsync(
        OrganizationId organizationId,
        AlertId alertId,
        CancellationToken cancellationToken);

    Task<bool> ExistsBySourceAsync(
        OrganizationId organizationId,
        string sourceType,
        Guid sourceEventId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
