using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class DriverAssignmentRepository(FleetyDbContext dbContext) : IDriverAssignmentRepository
{
    public async Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken)
    {
        await dbContext.DriverAssignments.AddAsync(assignment, cancellationToken);
    }

    public Task<DriverAssignment?> GetByIdAsync(
        OrganizationId organizationId,
        DriverAssignmentId assignmentId,
        CancellationToken cancellationToken)
    {
        return dbContext.DriverAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.Id == assignmentId,
            cancellationToken);
    }

    public Task<DriverAssignment?> GetActiveByVehicleAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return dbContext.DriverAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.VehicleId == vehicleId
                && assignment.EndedAt == null,
            cancellationToken);
    }

    public Task<DriverAssignment?> GetActiveByDriverAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken)
    {
        return dbContext.DriverAssignments.SingleOrDefaultAsync(
            assignment =>
                assignment.OrganizationId == organizationId
                && assignment.DriverId == driverId
                && assignment.EndedAt == null,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(
        OrganizationId organizationId,
        DriverId driverId,
        CancellationToken cancellationToken)
    {
        return await dbContext.DriverAssignments
            .Where(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.DriverId == driverId)
            .OrderByDescending(assignment => assignment.StartedAt)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
