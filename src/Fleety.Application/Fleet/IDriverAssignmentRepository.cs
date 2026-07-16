using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface IDriverAssignmentRepository
{
    Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken);

    Task<DriverAssignment?> GetByIdAsync(
        OrganizationId organizationId,
        DriverAssignmentId assignmentId,
        CancellationToken cancellationToken);

    Task<DriverAssignment?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task<DriverAssignment?> GetActiveByDriverAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
