using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Fleet;

public sealed class DriverAssignmentService(
    ICurrentOrganizationContext currentOrganization,
    IVehicleRepository vehicles,
    IDriverRepository drivers,
    IDriverAssignmentRepository assignments,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<DriverAssignmentDto>> AssignAsync(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleId = new VehicleId(request.VehicleId);
        var driverId = new DriverId(request.DriverId);

        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            vehicleId,
            cancellationToken);
        if (vehicle is null || vehicle.IsArchived)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.NotFound("Vehicle was not found."));
        }

        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            driverId,
            cancellationToken);
        if (driver is null || driver.IsArchived)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.NotFound("Driver was not found."));
        }

        if (driver.Status != DriverStatuses.Active)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.Validation("Only active drivers can be assigned."));
        }

        if (await assignments.GetActiveByVehicleAsync(
                currentOrganization.OrganizationId,
                vehicleId,
                cancellationToken) is not null)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.Conflict("Vehicle already has an active driver assignment."));
        }

        if (await assignments.GetActiveByDriverAsync(
                currentOrganization.OrganizationId,
                driverId,
                cancellationToken) is not null)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.Conflict("Driver already has an active vehicle assignment."));
        }

        var assignment = new DriverAssignment(
            DriverAssignmentId.New(),
            currentOrganization.OrganizationId,
            vehicleId,
            driverId,
            DateTimeOffset.UtcNow,
            currentOrganization.UserId.Value);

        await assignments.AddAsync(assignment, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.DriverAssignmentCreated,
            AuditTargetTypes.DriverAssignment,
            assignment.Id.Value,
            DriverAssignmentMetadata(assignment),
            cancellationToken);
        await assignments.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverAssignmentDto>.Success(ToDto(assignment));
    }

    public async Task<ApplicationResult<DriverAssignmentDto>> EndAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await assignments.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverAssignmentId(assignmentId),
            cancellationToken);

        if (assignment is null || !assignment.IsActive)
        {
            return ApplicationResult<DriverAssignmentDto>.Failure(
                ApplicationError.NotFound("Active driver assignment was not found."));
        }

        assignment.End(DateTimeOffset.UtcNow);
        await auditWriter.RecordAsync(
            AuditActions.DriverAssignmentEnded,
            AuditTargetTypes.DriverAssignment,
            assignment.Id.Value,
            DriverAssignmentMetadata(assignment),
            cancellationToken);
        await assignments.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DriverAssignmentDto>.Success(ToDto(assignment));
    }

    public async Task<ApplicationResult<IReadOnlyCollection<DriverAssignmentDto>>> ListByDriverAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var driver = await drivers.GetByIdAsync(
            currentOrganization.OrganizationId,
            new DriverId(driverId),
            cancellationToken);
        if (driver is null)
        {
            return ApplicationResult<IReadOnlyCollection<DriverAssignmentDto>>.Failure(
                ApplicationError.NotFound("Driver was not found."));
        }

        var results = await assignments.ListByDriverAsync(
            currentOrganization.OrganizationId,
            driver.Id,
            cancellationToken);

        return ApplicationResult<IReadOnlyCollection<DriverAssignmentDto>>.Success(
            results
                .OrderByDescending(assignment => assignment.StartedAt)
                .Select(ToDto)
                .ToArray());
    }

    private static DriverAssignmentDto ToDto(DriverAssignment assignment) =>
        new(
            assignment.Id.Value,
            assignment.OrganizationId.Value,
            assignment.VehicleId.Value,
            assignment.DriverId.Value,
            assignment.StartedAt,
            assignment.EndedAt,
            assignment.CreatedByUserId);

    private static IReadOnlyDictionary<string, object?> DriverAssignmentMetadata(DriverAssignment assignment) =>
        new Dictionary<string, object?>
        {
            ["vehicleId"] = assignment.VehicleId.Value,
            ["driverId"] = assignment.DriverId.Value,
            ["startedAt"] = assignment.StartedAt,
            ["endedAt"] = assignment.EndedAt
        };
}
