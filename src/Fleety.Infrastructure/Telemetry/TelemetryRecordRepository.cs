using Fleety.Application.Telemetry;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Telemetry;

public sealed class TelemetryRecordRepository(FleetyDbContext dbContext) : ITelemetryRecordRepository
{
    public async Task AddAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
    {
        await dbContext.TelemetryRecords.AddAsync(telemetryRecord, cancellationToken);
    }

    public Task<bool> ExistsByIdempotencyKeyAsync(
        OrganizationId organizationId,
        TrackingDeviceId trackingDeviceId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var normalizedIdempotencyKey = idempotencyKey.Trim();

        return dbContext.TelemetryRecords.AnyAsync(
            record =>
                record.OrganizationId == organizationId
                && record.TrackingDeviceId == trackingDeviceId
                && record.IdempotencyKey == normalizedIdempotencyKey,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return await dbContext.TelemetryRecords
            .Where(record =>
                record.OrganizationId == organizationId
                && record.VehicleId == vehicleId)
            .OrderByDescending(record => record.DeviceTimestamp)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
