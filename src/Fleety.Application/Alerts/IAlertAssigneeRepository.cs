using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public interface IAlertAssigneeRepository
{
    Task<IReadOnlyCollection<AlertAssigneeDto>> ListActiveAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task<bool> ExistsActiveAsync(
        OrganizationId organizationId,
        UserId userId,
        CancellationToken cancellationToken);
}
