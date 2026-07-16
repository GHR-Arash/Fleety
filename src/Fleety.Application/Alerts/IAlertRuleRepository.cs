using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertRuleRepository
{
    Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken);

    Task<AlertRule?> GetByIdAsync(
        OrganizationId organizationId,
        AlertRuleId alertRuleId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
