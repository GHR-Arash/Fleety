using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface IDriverRepository
{
    Task AddAsync(Driver driver, CancellationToken cancellationToken);

    Task<Driver?> GetByIdAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
