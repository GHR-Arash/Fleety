using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Telemetry;

public interface ILatestVehicleStateRepository
{
    Task<LatestVehicleState?> GetByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task AddAsync(LatestVehicleState latestVehicleState, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<LatestVehicleState>> ListByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
