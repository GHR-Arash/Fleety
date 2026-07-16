using Fleety.Processing;
using Fleety.Processing.Contracts;

namespace Fleety.Processing.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void ProcessingModule_HasStableName()
    {
        Assert.Equal("Fleety.Processing", ProcessingModule.Name);
        Assert.Equal("Fleety.Processing", typeof(ProcessingAssemblyMarker).Namespace);
    }
}
