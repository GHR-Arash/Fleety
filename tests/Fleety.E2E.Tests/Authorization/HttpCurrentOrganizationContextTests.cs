using System.Security.Claims;
using Fleety.Application.Authorization;
using Fleety.Web.Authorization;
using Microsoft.AspNetCore.Http;

namespace Fleety.E2E.Tests.Authorization;

public sealed class HttpCurrentOrganizationContextTests
{
    [Fact]
    public void CurrentContext_ResolvesUserOrganizationRolesAndVehicleGroups()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var vehicleGroupId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new Claim(ClaimTypes.Role, FleetyRoles.Dispatcher),
                new Claim(FleetyClaimTypes.VehicleGroupId, vehicleGroupId.ToString())
            ], "Test"))
        };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var current = new HttpCurrentOrganizationContext(accessor);

        Assert.Equal(organizationId, current.OrganizationId.Value);
        Assert.Equal(userId, current.UserId.Value);
        Assert.Contains(FleetyRoles.Dispatcher, current.Roles);
        Assert.Contains(vehicleGroupId, current.VehicleGroupIds);
    }

    [Fact]
    public void CurrentContext_RejectsMissingOrganizationClaim()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
            ], "Test"))
        };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var current = new HttpCurrentOrganizationContext(accessor);

        Assert.Throws<InvalidOperationException>(() => current.OrganizationId);
    }
}
