namespace Fleety.Domain.Fleet;

public readonly record struct DeviceAssignmentId(Guid Value)
{
    public static DeviceAssignmentId New() => new(Guid.NewGuid());
}
