using System.Security.Claims;
using Fleety.Application.Authorization;
using Fleety.Application.Identity;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Identity;

public sealed class OrganizationUserRepository(
    FleetyDbContext dbContext,
    UserManager<FleetyUser> userManager) : IOrganizationUserRepository
{
    public async Task<IReadOnlyCollection<OrganizationUserDto>> ListAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.OrganizationId == organizationId.Value)
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Email)
            .ToArrayAsync(cancellationToken);

        var groupNames = await GroupNamesAsync(organizationId, cancellationToken);
        var results = new List<OrganizationUserDto>();
        foreach (var user in users)
        {
            results.Add(await ToDtoAsync(user, groupNames));
        }

        return results;
    }

    public async Task<OrganizationUserDto?> GetAsync(
        OrganizationId organizationId,
        UserId userId,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        return user is null
            ? null
            : await ToDtoAsync(user, await GroupNamesAsync(organizationId, cancellationToken));
    }

    public async Task<OrganizationUserDto?> CreateAsync(
        OrganizationId organizationId,
        string displayName,
        string email,
        string temporaryPassword,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Guid> vehicleGroupIds,
        CancellationToken cancellationToken)
    {
        var user = new FleetyUser
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId.Value,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            IsActive = true
        };

        var created = await userManager.CreateAsync(user, temporaryPassword);
        if (!created.Succeeded)
        {
            return null;
        }

        var roleResult = await userManager.AddToRolesAsync(user, roles);
        if (!roleResult.Succeeded)
        {
            return null;
        }

        foreach (var vehicleGroupId in vehicleGroupIds)
        {
            await userManager.AddClaimAsync(
                user,
                new Claim(FleetyClaimTypes.VehicleGroupId, vehicleGroupId.ToString("D")));
        }

        return await GetAsync(organizationId, new UserId(user.Id), cancellationToken);
    }

    public async Task<IdentityOperationResult> UpdateDisplayNameAsync(
        OrganizationId organizationId,
        UserId userId,
        string displayName,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        user.DisplayName = displayName;
        return ToResult(await userManager.UpdateAsync(user));
    }

    public async Task<IdentityOperationResult> SetActiveAsync(
        OrganizationId organizationId,
        UserId userId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        user.IsActive = isActive;
        return ToResult(await userManager.UpdateAsync(user));
    }

    public async Task<IdentityOperationResult> ReplaceRolesAsync(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            return ToResult(removeResult);
        }

        return ToResult(await userManager.AddToRolesAsync(user, roles));
    }

    public async Task<IdentityOperationResult> ReplaceVehicleGroupClaimsAsync(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<Guid> vehicleGroupIds,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        var currentClaims = await userManager.GetClaimsAsync(user);
        foreach (var claim in currentClaims.Where(claim => claim.Type == FleetyClaimTypes.VehicleGroupId))
        {
            var remove = await userManager.RemoveClaimAsync(user, claim);
            if (!remove.Succeeded)
            {
                return ToResult(remove);
            }
        }

        foreach (var vehicleGroupId in vehicleGroupIds)
        {
            var add = await userManager.AddClaimAsync(
                user,
                new Claim(FleetyClaimTypes.VehicleGroupId, vehicleGroupId.ToString("D")));
            if (!add.Succeeded)
            {
                return ToResult(add);
            }
        }

        return IdentityOperationResult.Success();
    }

    public async Task<IdentityOperationResult> ResetPasswordAsync(
        OrganizationId organizationId,
        UserId userId,
        string temporaryPassword,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        if (await userManager.HasPasswordAsync(user))
        {
            var remove = await userManager.RemovePasswordAsync(user);
            if (!remove.Succeeded)
            {
                return ToResult(remove);
            }
        }

        return ToResult(await userManager.AddPasswordAsync(user, temporaryPassword));
    }

    public async Task<IdentityOperationResult> ChangePasswordAsync(
        OrganizationId organizationId,
        UserId userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await FindAsync(organizationId, userId, cancellationToken);
        if (user is null)
        {
            return IdentityOperationResult.Failure(["User was not found."]);
        }

        return ToResult(await userManager.ChangePasswordAsync(user, currentPassword, newPassword));
    }

    public async Task<int> CountActiveOrganizationAdministratorsAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        var admins = await userManager.GetUsersInRoleAsync(FleetyRoles.OrganizationAdministrator);
        return admins.Count(user => user.OrganizationId == organizationId.Value && user.IsActive);
    }

    private Task<FleetyUser?> FindAsync(
        OrganizationId organizationId,
        UserId userId,
        CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(
            user => user.OrganizationId == organizationId.Value && user.Id == userId.Value,
            cancellationToken);

    private async Task<OrganizationUserDto> ToDtoAsync(
        FleetyUser user,
        IReadOnlyDictionary<Guid, string> groupNames)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var vehicleGroupIds = roles.Contains(FleetyRoles.OrganizationAdministrator)
            ? []
            : (await userManager.GetClaimsAsync(user))
                .Where(claim => claim.Type == FleetyClaimTypes.VehicleGroupId)
                .Select(claim => Guid.TryParse(claim.Value, out var id) ? id : Guid.Empty)
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToArray();

        return new OrganizationUserDto(
            user.Id,
            user.OrganizationId,
            user.DisplayName,
            user.Email ?? string.Empty,
            user.IsActive,
            roles,
            vehicleGroupIds,
            vehicleGroupIds.Length == 0
                ? "All groups"
                : string.Join(", ", vehicleGroupIds.Select(id => groupNames.GetValueOrDefault(id, "Unknown group"))));
    }

    private async Task<IReadOnlyDictionary<Guid, string>> GroupNamesAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleGroups
            .AsNoTracking()
            .Where(group => group.OrganizationId == organizationId)
            .ToDictionaryAsync(group => group.Id.Value, group => group.Name, cancellationToken);

    private static IdentityOperationResult ToResult(IdentityResult result) =>
        result.Succeeded
            ? IdentityOperationResult.Success()
            : IdentityOperationResult.Failure(result.Errors.Select(error => error.Description).ToArray());
}
