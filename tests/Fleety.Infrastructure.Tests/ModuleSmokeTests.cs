using Fleety.Infrastructure;
using Fleety.Infrastructure.Composition;

namespace Fleety.Infrastructure.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void InfrastructureModule_HasStableName()
    {
        Assert.Equal("Fleety.Infrastructure", InfrastructureModule.Name);
        Assert.Equal("Fleety.Infrastructure", typeof(InfrastructureAssemblyMarker).Namespace);
    }
}
