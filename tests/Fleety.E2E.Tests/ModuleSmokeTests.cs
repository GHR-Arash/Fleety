using Fleety.Web.Composition;

namespace Fleety.E2E.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void WebComposition_ExposesModuleNames()
    {
        Assert.Contains("Fleety.Infrastructure", FleetyModules.Names);
        Assert.Contains("/api/ingestion/http/telemetry", FleetyModules.Names);
        Assert.Contains("Fleety.Processing", FleetyModules.Names);
    }
}
