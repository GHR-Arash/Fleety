using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class TrackingDeviceRepository(FleetyDbContext dbContext) : ITrackingDeviceRepository
{
    public async Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
    {
        await dbContext.TrackingDevices.AddAsync(device, cancellationToken);
    }

    public Task<bool> ExistsActiveExternalDeviceIdAsync(
        OrganizationId organizationId,
        string externalDeviceId,
        TrackingDeviceId? excludedDeviceId,
        CancellationToken cancellationToken)
    {
        var normalizedExternalDeviceId = externalDeviceId.Trim().ToLower();

        return dbContext.TrackingDevices.AnyAsync(
            device =>
                device.OrganizationId == organizationId
                && device.Status == TrackingDeviceStatuses.Active
                && device.ExternalDeviceId.ToLower() == normalizedExternalDeviceId
                && (excludedDeviceId == null || device.Id != excludedDeviceId),
            cancellationToken);
    }

    public Task<TrackingDevice?> GetByIdAsync(
        OrganizationId organizationId,
        TrackingDeviceId deviceId,
        CancellationToken cancellationToken)
    {
        return dbContext.TrackingDevices.SingleOrDefaultAsync(
            device =>
                device.OrganizationId == organizationId
                && device.Id == deviceId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
        string externalDeviceId,
        CancellationToken cancellationToken)
    {
        var normalizedExternalDeviceId = externalDeviceId.Trim().ToLower();

        return await dbContext.TrackingDevices
            .Where(device => device.ExternalDeviceId.ToLower() == normalizedExternalDeviceId)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.TrackingDevices
            .Where(device =>
                device.OrganizationId == organizationId
                && device.Status != TrackingDeviceStatuses.Archived)
            .OrderBy(device => device.ExternalDeviceId)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
