using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Telemetry;

public interface ITelemetryRecordRepository
{
    Task AddAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken);

    Task<bool> ExistsByIdempotencyKeyAsync(
        OrganizationId organizationId,
        TrackingDeviceId trackingDeviceId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleTimeRangeAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
