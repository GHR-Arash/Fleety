using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface ITrackingDeviceRepository
{
    Task AddAsync(TrackingDevice device, CancellationToken cancellationToken);

    Task<bool> ExistsActiveExternalDeviceIdAsync(
        OrganizationId organizationId,
        string externalDeviceId,
        TrackingDeviceId? excludedDeviceId,
        CancellationToken cancellationToken);

    Task<TrackingDevice?> GetByIdAsync(
        OrganizationId organizationId,
        TrackingDeviceId deviceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
        string externalDeviceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
