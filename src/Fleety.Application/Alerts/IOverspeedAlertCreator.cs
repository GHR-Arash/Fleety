using Fleety.Domain.Telemetry;

namespace Fleety.Application.Alerts;

public interface IOverspeedAlertCreator
{
    Task CreateAlertAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken);
}
