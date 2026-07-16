using System.Text.Json;
using Fleety.Application.Authorization;
using Fleety.Domain.Auditing;

namespace Fleety.Application.Auditing;

public sealed class AuditWriter(
    ICurrentOrganizationContext currentOrganization,
    IAuditRepository auditRecords) : IAuditWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task RecordAsync(
        string action,
        string targetType,
        Guid targetId,
        IReadOnlyDictionary<string, object?> metadata,
        CancellationToken cancellationToken)
    {
        var auditRecord = new AuditRecord(
            AuditRecordId.New(),
            currentOrganization.OrganizationId,
            currentOrganization.UserId,
            action,
            targetType,
            targetId.ToString("D"),
            DateTimeOffset.UtcNow,
            JsonSerializer.Serialize(metadata, JsonOptions));

        await auditRecords.AddAsync(auditRecord, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return auditRecords.SaveChangesAsync(cancellationToken);
    }
}
