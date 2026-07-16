using Fleety.Ingestion;
using Fleety.Ingestion.Contracts;

namespace Fleety.Ingestion.Tests;

public sealed class ModuleSmokeTests
{
    [Fact]
    public void HttpTelemetryRoute_MatchesSpec()
    {
        Assert.Equal("/api/ingestion/http/telemetry", TelemetryIngestionDefaults.HttpTelemetryRoute);
        Assert.Equal("Fleety.Ingestion", typeof(IngestionAssemblyMarker).Namespace);
    }
}
