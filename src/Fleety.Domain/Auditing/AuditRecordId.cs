namespace Fleety.Domain.Auditing;

public readonly record struct AuditRecordId(Guid Value)
{
    public static AuditRecordId New() => new(Guid.NewGuid());
}
