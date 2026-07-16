using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Fleet;

public sealed class DeviceAssignmentService(
    ICurrentOrganizationContext currentOrganization,
    IVehicleRepository vehicles,
    ITrackingDeviceRepository devices,
    IDeviceAssignmentRepository assignments,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<DeviceAssignmentDto>> AssignAsync(
        Guid vehicleIdValue,
        CreateDeviceAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleId = new VehicleId(vehicleIdValue);
        var trackingDeviceId = new TrackingDeviceId(request.TrackingDeviceId);

        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            vehicleId,
            cancellationToken);
        if (vehicle is null || vehicle.IsArchived)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.NotFound("Vehicle was not found."));
        }

        var device = await devices.GetByIdAsync(
            currentOrganization.OrganizationId,
            trackingDeviceId,
            cancellationToken);
        if (device is null || device.IsArchived)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.NotFound("Tracking device was not found."));
        }

        if (device.Status != TrackingDeviceStatuses.Active)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.Validation("Only active tracking devices can be assigned."));
        }

        if (await assignments.GetActiveByVehicleAsync(
                currentOrganization.OrganizationId,
                vehicleId,
                cancellationToken) is not null)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.Conflict("Vehicle already has an active device assignment."));
        }

        if (await assignments.GetActiveByDeviceAsync(
                currentOrganization.OrganizationId,
                trackingDeviceId,
                cancellationToken) is not null)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.Conflict("Tracking device already has an active vehicle assignment."));
        }

        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            currentOrganization.OrganizationId,
            vehicleId,
            trackingDeviceId,
            DateTimeOffset.UtcNow,
            currentOrganization.UserId.Value);

        await assignments.AddAsync(assignment, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.DeviceAssignmentCreated,
            AuditTargetTypes.DeviceAssignment,
            assignment.Id.Value,
            DeviceAssignmentMetadata(assignment),
            cancellationToken);
        await assignments.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DeviceAssignmentDto>.Success(ToDto(assignment));
    }

    public async Task<ApplicationResult<DeviceAssignmentDto>> EndActiveForVehicleAsync(
        Guid vehicleIdValue,
        CancellationToken cancellationToken = default)
    {
        var vehicleId = new VehicleId(vehicleIdValue);
        var assignment = await assignments.GetActiveByVehicleAsync(
            currentOrganization.OrganizationId,
            vehicleId,
            cancellationToken);

        if (assignment is null)
        {
            return ApplicationResult<DeviceAssignmentDto>.Failure(
                ApplicationError.NotFound("Active device assignment was not found."));
        }

        assignment.End(DateTimeOffset.UtcNow);
        await auditWriter.RecordAsync(
            AuditActions.DeviceAssignmentEnded,
            AuditTargetTypes.DeviceAssignment,
            assignment.Id.Value,
            DeviceAssignmentMetadata(assignment),
            cancellationToken);
        await assignments.SaveChangesAsync(cancellationToken);

        return ApplicationResult<DeviceAssignmentDto>.Success(ToDto(assignment));
    }

    public async Task<ApplicationResult<IReadOnlyCollection<DeviceAssignmentDto>>> ListByVehicleAsync(
        Guid vehicleIdValue,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicles.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleId(vehicleIdValue),
            cancellationToken);
        if (vehicle is null)
        {
            return ApplicationResult<IReadOnlyCollection<DeviceAssignmentDto>>.Failure(
                ApplicationError.NotFound("Vehicle was not found."));
        }

        var results = await assignments.ListByVehicleAsync(
            currentOrganization.OrganizationId,
            vehicle.Id,
            cancellationToken);

        return ApplicationResult<IReadOnlyCollection<DeviceAssignmentDto>>.Success(
            results
                .OrderByDescending(assignment => assignment.StartedAt)
                .Select(ToDto)
                .ToArray());
    }

    private static DeviceAssignmentDto ToDto(DeviceAssignment assignment) =>
        new(
            assignment.Id.Value,
            assignment.OrganizationId.Value,
            assignment.VehicleId.Value,
            assignment.TrackingDeviceId.Value,
            assignment.StartedAt,
            assignment.EndedAt,
            assignment.CreatedByUserId);

    private static IReadOnlyDictionary<string, object?> DeviceAssignmentMetadata(DeviceAssignment assignment) =>
        new Dictionary<string, object?>
        {
            ["vehicleId"] = assignment.VehicleId.Value,
            ["trackingDeviceId"] = assignment.TrackingDeviceId.Value,
            ["startedAt"] = assignment.StartedAt,
            ["endedAt"] = assignment.EndedAt
        };
}
