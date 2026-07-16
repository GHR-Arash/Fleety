namespace Fleety.Domain.Fleet;

public readonly record struct DriverId(Guid Value)
{
    public static DriverId New() => new(Guid.NewGuid());
}
