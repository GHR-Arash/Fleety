using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;

namespace Fleety.Application.Trips;

public interface ITripProcessor
{
    Task<Trip?> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        DriverId? driverId,
        CancellationToken cancellationToken);
}
