using Fleety.Application.Alerts;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Alerts;

public sealed class AlertAssigneeRepository(FleetyDbContext dbContext) : IAlertAssigneeRepository
{
    public async Task<IReadOnlyCollection<AlertAssigneeDto>> ListActiveAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Where(user => user.OrganizationId == organizationId.Value && user.IsActive)
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Email)
            .Select(user => new AlertAssigneeDto(
                user.Id,
                user.DisplayName,
                user.Email ?? string.Empty))
            .ToArrayAsync(cancellationToken);
    }

    public Task<bool> ExistsActiveAsync(
        OrganizationId organizationId,
        UserId userId,
        CancellationToken cancellationToken)
    {
        return dbContext.Users
            .AsNoTracking()
            .AnyAsync(
                user => user.OrganizationId == organizationId.Value
                    && user.Id == userId.Value
                    && user.IsActive,
                cancellationToken);
    }
}
