namespace Fleety.Domain.Maintenance;

public readonly record struct MaintenancePlanId(Guid Value)
{
    public static MaintenancePlanId New() => new(Guid.NewGuid());
}
