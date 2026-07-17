using Fleety.Application.Authorization;

namespace Fleety.Application.Alerts;

public sealed class AlertAssigneeService(
    ICurrentOrganizationContext currentOrganization,
    IAlertAssigneeRepository assignees)
{
    /// <summary>Lists active users in the current organization who can own alerts.</summary>
    public Task<IReadOnlyCollection<AlertAssigneeDto>> ListAsync(
        CancellationToken cancellationToken = default) =>
        assignees.ListActiveAsync(currentOrganization.OrganizationId, cancellationToken);
}
