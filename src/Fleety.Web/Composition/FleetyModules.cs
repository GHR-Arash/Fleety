using Fleety.Infrastructure.Composition;
using Fleety.Ingestion.Contracts;
using Fleety.Processing.Contracts;

namespace Fleety.Web.Composition;

public static class FleetyModules
{
    public static IReadOnlyList<string> Names { get; } =
    [
        InfrastructureModule.Name,
        TelemetryIngestionDefaults.HttpTelemetryRoute,
        ProcessingModule.Name
    ];
}
