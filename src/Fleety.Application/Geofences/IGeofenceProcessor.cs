using Fleety.Domain.Telemetry;
using Fleety.Domain.Geofences;

namespace Fleety.Application.Geofences;

public interface IGeofenceProcessor
{
    Task<IReadOnlyCollection<GeofenceEvent>> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        CancellationToken cancellationToken);
}
