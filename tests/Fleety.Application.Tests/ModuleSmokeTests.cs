using Fleety.Application;
using Fleety.Application.Authorization;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void ApplicationAssemblyMarker_IsAvailable()
    {
        Assert.Equal("Fleety.Application", typeof(ApplicationAssemblyMarker).Namespace);
    }

    [Fact]
    public void UserAccessScope_CarriesTenantBoundary()
    {
        var organizationId = OrganizationId.New();
        var userId = UserId.New();
        var scope = new UserAccessScope(organizationId, userId, ["Dispatcher"], []);

        Assert.Equal(organizationId, scope.OrganizationId);
        Assert.Contains("Dispatcher", scope.Roles);
    }
}
