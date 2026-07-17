using Fleety.Application.Identity;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Identity;

public sealed class OrganizationSettingsRepository(FleetyDbContext dbContext) : IOrganizationSettingsRepository
{
    public async Task<OrganizationSettingsDto?> GetAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        var organization = await dbContext.Organizations
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == organizationId, cancellationToken);

        return organization is null
            ? null
            : new OrganizationSettingsDto(
                organization.Id.Value,
                organization.Name,
                organization.DefaultTimezone);
    }

    public async Task<OrganizationSettingsDto?> UpdateAsync(
        OrganizationId organizationId,
        string name,
        string defaultTimezone,
        CancellationToken cancellationToken)
    {
        var organization = await dbContext.Organizations
            .SingleOrDefaultAsync(candidate => candidate.Id == organizationId, cancellationToken);
        if (organization is null)
        {
            return null;
        }

        organization.UpdateDetails(name, defaultTimezone, DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new OrganizationSettingsDto(
            organization.Id.Value,
            organization.Name,
            organization.DefaultTimezone);
    }
}
