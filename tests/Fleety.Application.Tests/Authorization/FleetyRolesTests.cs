using Fleety.Application.Authorization;

namespace Fleety.Application.Tests.Authorization;

public sealed class FleetyRolesTests
{
    [Fact]
    public void All_IncludesDefaultPhaseOneRoles()
    {
        Assert.Contains(FleetyRoles.OrganizationAdministrator, FleetyRoles.All);
        Assert.Contains(FleetyRoles.FleetManager, FleetyRoles.All);
        Assert.Contains(FleetyRoles.Dispatcher, FleetyRoles.All);
        Assert.Contains(FleetyRoles.MaintenanceManager, FleetyRoles.All);
        Assert.Contains(FleetyRoles.Driver, FleetyRoles.All);
        Assert.Contains(FleetyRoles.ReadOnlyViewer, FleetyRoles.All);
    }

    [Fact]
    public void All_DoesNotContainDuplicates()
    {
        Assert.Equal(FleetyRoles.All.Count, FleetyRoles.All.Distinct().Count());
    }
}
