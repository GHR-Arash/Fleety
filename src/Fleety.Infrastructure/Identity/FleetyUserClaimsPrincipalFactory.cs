using System.Security.Claims;
using Fleety.Application.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Fleety.Infrastructure.Identity;

public sealed class FleetyUserClaimsPrincipalFactory(
    UserManager<FleetyUser> userManager,
    RoleManager<FleetyRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<FleetyUser, FleetyRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(FleetyUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(FleetyClaimTypes.OrganizationId, user.OrganizationId.ToString()));

        return identity;
    }
}
