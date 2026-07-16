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

    public async Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleTimeRangeAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var vehicleTelemetry = dbContext.TelemetryRecords
            .Where(record =>
                record.OrganizationId == organizationId
                && record.VehicleId == vehicleId);

        if (dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            var records = await vehicleTelemetry.ToArrayAsync(cancellationToken);

            return records
                .Where(record => record.DeviceTimestamp >= from && record.DeviceTimestamp <= to)
                .OrderBy(record => record.DeviceTimestamp)
                .ThenBy(record => record.ReceivedAt)
                .ToArray();
        }

        return await vehicleTelemetry
            .Where(record => record.DeviceTimestamp >= from && record.DeviceTimestamp <= to)
            .OrderBy(record => record.DeviceTimestamp)
            .ThenBy(record => record.ReceivedAt)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
