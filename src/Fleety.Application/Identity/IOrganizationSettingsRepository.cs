using Fleety.Domain.Identity;

namespace Fleety.Application.Identity;

public interface IOrganizationSettingsRepository
{
    Task<OrganizationSettingsDto?> GetAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task<OrganizationSettingsDto?> UpdateAsync(
        OrganizationId organizationId,
        string name,
        string defaultTimezone,
        CancellationToken cancellationToken);
}
