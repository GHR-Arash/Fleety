namespace Fleety.Application.Auditing;

public sealed class NullAuditWriter : IAuditWriter
{
    public static NullAuditWriter Instance { get; } = new();

    private NullAuditWriter()
    {
    }

    public Task RecordAsync(
        string action,
        string targetType,
        Guid targetId,
        IReadOnlyDictionary<string, object?> metadata,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
