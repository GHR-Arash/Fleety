using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface IVehicleRepository
{
    Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken);

    Task<bool> ExistsActivePlateAsync(
        OrganizationId organizationId,
        string plateNumber,
        VehicleId? excludedVehicleId,
        CancellationToken cancellationToken);

    Task<Vehicle?> GetByIdAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
