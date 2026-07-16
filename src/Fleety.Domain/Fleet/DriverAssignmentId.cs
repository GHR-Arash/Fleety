namespace Fleety.Domain.Fleet;

public readonly record struct DriverAssignmentId(Guid Value)
{
    public static DriverAssignmentId New() => new(Guid.NewGuid());
}
