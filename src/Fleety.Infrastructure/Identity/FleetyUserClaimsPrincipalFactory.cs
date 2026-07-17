using System.Security.Claims;
using Fleety.Application.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Fleety.Infrastructure.Identity;

public sealed class FleetyUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<FleetyUser, FleetyRole>
{
    private readonly UserManager<FleetyUser> userManager;

    public FleetyUserClaimsPrincipalFactory(
        UserManager<FleetyUser> userManager,
        RoleManager<FleetyRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
        this.userManager = userManager;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(FleetyUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(FleetyClaimTypes.OrganizationId, user.OrganizationId.ToString()));
        var claims = await userManager.GetClaimsAsync(user);
        foreach (var claim in claims.Where(claim => claim.Type == FleetyClaimTypes.VehicleGroupId))
        {
            identity.AddClaim(claim);
        }

        return identity;
    }
}
