using Fleety.Domain.Identity;

namespace Fleety.Domain.Fleet;

public sealed class DeviceAssignment
{
    private DeviceAssignment()
    {
    }

    public DeviceAssignment(
        DeviceAssignmentId id,
        OrganizationId organizationId,
        VehicleId vehicleId,
        TrackingDeviceId trackingDeviceId,
        DateTimeOffset startedAt,
        Guid? createdByUserId = null)
    {
        if (startedAt == default)
        {
            throw new ArgumentException("Assignment start timestamp is required.", nameof(startedAt));
        }

        Id = id;
        OrganizationId = organizationId;
        VehicleId = vehicleId;
        TrackingDeviceId = trackingDeviceId;
        StartedAt = startedAt;
        CreatedByUserId = createdByUserId;
    }

    public DeviceAssignmentId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public TrackingDeviceId TrackingDeviceId { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public Guid? CreatedByUserId { get; private set; }

    public bool IsActive => EndedAt is null;

    public void End(DateTimeOffset endedAt)
    {
        if (endedAt == default)
        {
            throw new ArgumentException("Assignment end timestamp is required.", nameof(endedAt));
        }

        if (!IsActive)
        {
            throw new InvalidOperationException("Device assignment is already ended.");
        }

        if (endedAt < StartedAt)
        {
            throw new ArgumentOutOfRangeException(nameof(endedAt), "Assignment end cannot be before start.");
        }

        EndedAt = endedAt;
    }
}
