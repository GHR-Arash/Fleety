using Fleety.Domain;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void DomainAssemblyMarker_IsAvailable()
    {
        Assert.Equal("Fleety.Domain", typeof(DomainAssemblyMarker).Namespace);
    }

    [Fact]
    public void OrganizationId_NewCreatesValue()
    {
        Assert.NotEqual(Guid.Empty, OrganizationId.New().Value);
    }
}
