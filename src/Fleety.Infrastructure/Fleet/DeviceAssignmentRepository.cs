using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class DeviceAssignmentRepository(FleetyDbContext dbContext) : IDeviceAssignmentRepository
{
    public async Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken)
    {
        await dbContext.DeviceAssignments.AddAsync(assignment, cancellationToken);
    }

    public Task<DeviceAssignment?> GetByIdAsync(
        OrganizationId organizationId,
        DeviceAssignmentId assignmentId,
        CancellationToken cancellationToken)
    {
        return dbContext.DeviceAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.Id == assignmentId,
            cancellationToken);
    }

    public Task<DeviceAssignment?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return dbContext.DeviceAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.VehicleId == vehicleId
                && assignment.EndedAt == null,
            cancellationToken);
    }

    public Task<DeviceAssignment?> GetActiveByDeviceAsync(
        OrganizationId organizationId,
        TrackingDeviceId trackingDeviceId,
        CancellationToken cancellationToken)
    {
        return dbContext.DeviceAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.TrackingDeviceId == trackingDeviceId
                && assignment.EndedAt == null,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return await dbContext.DeviceAssignments
            .Where(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.VehicleId == vehicleId)
            .OrderByDescending(assignment => assignment.StartedAt)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
