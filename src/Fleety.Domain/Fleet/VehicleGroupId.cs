namespace Fleety.Domain.Fleet;

public readonly record struct VehicleGroupId(Guid Value)
{
    public static VehicleGroupId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
