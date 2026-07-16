using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Fleet;

public interface IDeviceAssignmentRepository
{
    Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken);

    Task<DeviceAssignment?> GetByIdAsync(
        OrganizationId organizationId,
        DeviceAssignmentId assignmentId,
        CancellationToken cancellationToken);

    Task<DeviceAssignment?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task<DeviceAssignment?> GetActiveByDeviceAsync(
        OrganizationId organizationId,
        TrackingDeviceId trackingDeviceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
