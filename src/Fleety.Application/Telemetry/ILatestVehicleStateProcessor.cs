using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Telemetry;

public interface ILatestVehicleStateProcessor
{
    Task<LatestVehicleState> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        CancellationToken cancellationToken);

    Task<int> EvaluateOfflineAsync(
        OrganizationId organizationId,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
