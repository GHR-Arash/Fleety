namespace Fleety.Domain.Maintenance;

public readonly record struct MaintenanceRecordId(Guid Value)
{
    public static MaintenanceRecordId New() => new(Guid.NewGuid());
}
