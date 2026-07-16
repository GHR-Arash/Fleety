using Fleety.Domain.Auditing;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Auditing;

public sealed class AuditRecordTests
{
    [Fact]
    public void Constructor_CreatesAuditRecord()
    {
        var organizationId = OrganizationId.New();
        var actorUserId = UserId.New();
        var occurredAt = DateTimeOffset.UtcNow;

        var record = new AuditRecord(
            AuditRecordId.New(),
            organizationId,
            actorUserId,
            "Vehicle.Created",
            "Vehicle",
            Guid.NewGuid().ToString("D"),
            occurredAt,
            "{\"plateNumber\":\"ABC-123\"}");

        Assert.Equal(organizationId, record.OrganizationId);
        Assert.Equal(actorUserId, record.ActorUserId);
        Assert.Equal("Vehicle.Created", record.Action);
        Assert.Equal("Vehicle", record.TargetType);
        Assert.Equal(occurredAt, record.OccurredAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_RejectsMissingAction(string action)
    {
        Assert.Throws<ArgumentException>(() => new AuditRecord(
            AuditRecordId.New(),
            OrganizationId.New(),
            UserId.New(),
            action,
            "Vehicle",
            Guid.NewGuid().ToString("D"),
            DateTimeOffset.UtcNow,
            "{}"));
    }

    [Fact]
    public void Constructor_RejectsMissingOccurredAt()
    {
        Assert.Throws<ArgumentException>(() => new AuditRecord(
            AuditRecordId.New(),
            OrganizationId.New(),
            UserId.New(),
            "Vehicle.Created",
            "Vehicle",
            Guid.NewGuid().ToString("D"),
            default,
            "{}"));
    }
}
