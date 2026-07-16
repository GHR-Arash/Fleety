using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Fleet;

public sealed class DeviceAssignmentTests
{
    [Fact]
    public void Constructor_CreatesActiveAssignment()
    {
        var startedAt = DateTimeOffset.UtcNow;
        var createdByUserId = Guid.NewGuid();

        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            startedAt,
            createdByUserId);

        Assert.True(assignment.IsActive);
        Assert.Null(assignment.EndedAt);
        Assert.Equal(startedAt, assignment.StartedAt);
        Assert.Equal(createdByUserId, assignment.CreatedByUserId);
    }

    [Fact]
    public void Constructor_RejectsDefaultStartTimestamp()
    {
        Assert.Throws<ArgumentException>(() =>
            new DeviceAssignment(
                DeviceAssignmentId.New(),
                OrganizationId.New(),
                VehicleId.New(),
                TrackingDeviceId.New(),
                default));
    }

    [Fact]
    public void End_ClosesAssignment()
    {
        var startedAt = DateTimeOffset.UtcNow;
        var endedAt = startedAt.AddMinutes(5);
        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            startedAt);

        assignment.End(endedAt);

        Assert.False(assignment.IsActive);
        Assert.Equal(endedAt, assignment.EndedAt);
    }

    [Fact]
    public void End_RejectsDoubleEnd()
    {
        var startedAt = DateTimeOffset.UtcNow;
        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            startedAt);
        assignment.End(startedAt);

        Assert.Throws<InvalidOperationException>(() => assignment.End(startedAt.AddMinutes(1)));
    }

    [Fact]
    public void End_RejectsEndBeforeStart()
    {
        var startedAt = DateTimeOffset.UtcNow;
        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            TrackingDeviceId.New(),
            startedAt);

        Assert.Throws<ArgumentOutOfRangeException>(() => assignment.End(startedAt.AddTicks(-1)));
    }
}
