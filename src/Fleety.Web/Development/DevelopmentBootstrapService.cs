using Fleety.Application.Authorization;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Infrastructure.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Fleety.Web.Development;

public sealed class DevelopmentBootstrapService(
    FleetyDbContext dbContext,
    RoleManager<FleetyRole> roleManager,
    UserManager<FleetyUser> userManager,
    IOptions<DevelopmentBootstrapOptions> options)
    : IDevelopmentBootstrapService
{
    public async Task<DevelopmentBootstrapResult> BootstrapAsync(CancellationToken cancellationToken = default)
    {
        var bootstrapOptions = options.Value;
        var validationErrors = bootstrapOptions.Validate();
        if (validationErrors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", validationErrors));
        }

        await dbContext.Database.MigrateAsync(cancellationToken);

        var organization = await dbContext.Organizations
            .SingleOrDefaultAsync(
                candidate => candidate.Name == bootstrapOptions.OrganizationName,
                cancellationToken);

        if (organization is null)
        {
            organization = new Organization(
                OrganizationId.New(),
                bootstrapOptions.OrganizationName,
                bootstrapOptions.OrganizationTimezone);

            await dbContext.Organizations.AddAsync(organization, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var roleName in FleetyRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new FleetyRole
                {
                    Name = roleName
                });
                ThrowIfFailed(roleResult, $"Could not create role '{roleName}'.");
            }
        }

        var adminUser = await userManager.FindByEmailAsync(bootstrapOptions.AdminEmail);
        if (adminUser is null)
        {
            adminUser = new FleetyUser
            {
                UserName = bootstrapOptions.AdminEmail,
                Email = bootstrapOptions.AdminEmail,
                EmailConfirmed = true,
                OrganizationId = organization.Id.Value,
                DisplayName = bootstrapOptions.AdminDisplayName,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(adminUser, bootstrapOptions.AdminPassword);
            ThrowIfFailed(createResult, "Could not create development admin user.");
        }
        else
        {
            adminUser.OrganizationId = organization.Id.Value;
            adminUser.DisplayName = bootstrapOptions.AdminDisplayName;
            adminUser.IsActive = true;
            adminUser.EmailConfirmed = true;

            var updateResult = await userManager.UpdateAsync(adminUser);
            ThrowIfFailed(updateResult, "Could not update development admin user.");

            if (await userManager.HasPasswordAsync(adminUser))
            {
                var removeResult = await userManager.RemovePasswordAsync(adminUser);
                ThrowIfFailed(removeResult, "Could not reset development admin password.");
            }

            var addPasswordResult = await userManager.AddPasswordAsync(adminUser, bootstrapOptions.AdminPassword);
            ThrowIfFailed(addPasswordResult, "Could not set development admin password.");
        }

        if (!await userManager.IsInRoleAsync(adminUser, FleetyRoles.OrganizationAdministrator))
        {
            var addRoleResult = await userManager.AddToRoleAsync(
                adminUser,
                FleetyRoles.OrganizationAdministrator);
            ThrowIfFailed(addRoleResult, "Could not assign development admin role.");
        }

        return new DevelopmentBootstrapResult(
            organization.Id.Value,
            organization.Name,
            adminUser.Id,
            adminUser.Email ?? bootstrapOptions.AdminEmail,
            (await userManager.GetRolesAsync(adminUser)).ToArray());
    }

    private static void ThrowIfFailed(IdentityResult result, string message)
    {
        if (result.Succeeded)
        {
            return;
        }

        throw new InvalidOperationException(
            $"{message} {string.Join(" ", result.Errors.Select(error => error.Description))}");
    }
}
