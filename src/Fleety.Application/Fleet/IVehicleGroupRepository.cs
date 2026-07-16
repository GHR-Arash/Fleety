using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface IVehicleGroupRepository
{
    Task<bool> ExistsByNameAsync(
        OrganizationId organizationId,
        string name,
        VehicleGroupId? excludedVehicleGroupId,
        CancellationToken cancellationToken);

    Task<VehicleGroup?> GetByIdAsync(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
