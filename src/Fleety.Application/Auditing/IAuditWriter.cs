namespace Fleety.Application.Auditing;

public interface IAuditWriter
{
    Task RecordAsync(
        string action,
        string targetType,
        Guid targetId,
        IReadOnlyDictionary<string, object?> metadata,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
