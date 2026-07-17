using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Tests.Alerts;

public sealed class AlertTests
{
    [Fact]
    public void Constructor_CreatesOpenAlert()
    {
        var alert = NewAlert();

        Assert.Equal(AlertStatuses.Open, alert.Status);
        Assert.Equal(AlertSourceTypes.GeofenceEvent, alert.SourceType);
        Assert.Equal(AlertSeverities.Medium, alert.Severity);
        Assert.Equal(alert.CreatedAt, alert.UpdatedAt);
    }

    [Fact]
    public void Constructor_CapturesAlertRuleLink()
    {
        var alertRuleId = AlertRuleId.New();
        var alert = NewAlert(alertRuleId);

        Assert.Equal(alertRuleId, alert.AlertRuleId);
    }

    [Fact]
    public void Acknowledge_MovesOpenAlertToAcknowledged()
    {
        var alert = NewAlert();
        var userId = UserId.New();
        var acknowledgedAt = Timestamp(12);

        alert.Acknowledge(userId, acknowledgedAt);

        Assert.Equal(AlertStatuses.Acknowledged, alert.Status);
        Assert.Equal(userId, alert.AcknowledgedByUserId);
        Assert.Equal(acknowledgedAt, alert.AcknowledgedAt);
        Assert.Equal(acknowledgedAt, alert.UpdatedAt);
    }

    [Fact]
    public void Resolve_MovesOpenAlertToResolved()
    {
        var alert = NewAlert();
        var userId = UserId.New();
        var resolvedAt = Timestamp(13);

        alert.Resolve(userId, resolvedAt);

        Assert.Equal(AlertStatuses.Resolved, alert.Status);
        Assert.Equal(userId, alert.ResolvedByUserId);
        Assert.Equal(resolvedAt, alert.ResolvedAt);
    }

    [Fact]
    public void Acknowledge_ThrowsForResolvedAlert()
    {
        var alert = NewAlert();
        alert.Resolve(UserId.New(), Timestamp(13));

        Assert.Throws<InvalidOperationException>(() => alert.Acknowledge(UserId.New(), Timestamp(14)));
    }

    [Fact]
    public void AssignTo_StoresAssigneeAndTimestamp()
    {
        var alert = NewAlert();
        var userId = UserId.New();
        var assignedAt = Timestamp(12);

        alert.AssignTo(userId, assignedAt);

        Assert.Equal(userId, alert.AssignedToUserId);
        Assert.Equal(assignedAt, alert.AssignedAt);
        Assert.Equal(assignedAt, alert.UpdatedAt);
    }

    [Fact]
    public void Unassign_ClearsAssignee()
    {
        var alert = NewAlert();
        alert.AssignTo(UserId.New(), Timestamp(12));

        alert.Unassign(Timestamp(13));

        Assert.Null(alert.AssignedToUserId);
        Assert.Null(alert.AssignedAt);
        Assert.Equal(Timestamp(13), alert.UpdatedAt);
    }

    [Fact]
    public void AddNote_TrimsAndStoresNote()
    {
        var alert = NewAlert();
        var userId = UserId.New();

        var note = alert.AddNote(AlertNoteId.New(), userId, " Driver contacted ", Timestamp(12));

        Assert.Equal("Driver contacted", note.Body);
        Assert.Equal(userId, note.AuthorUserId);
        Assert.Same(note, Assert.Single(alert.Notes));
        Assert.Equal(Timestamp(12), alert.UpdatedAt);
    }

    [Fact]
    public void AddNote_RejectsBlankBody()
    {
        var alert = NewAlert();

        Assert.Throws<ArgumentException>(() =>
            alert.AddNote(AlertNoteId.New(), UserId.New(), "   ", Timestamp(12)));
    }

    [Fact]
    public void Escalate_SetsLevelAndEscalationMetadata()
    {
        var alert = NewAlert();
        var userId = UserId.New();
        var escalatedAt = Timestamp(12);

        alert.Escalate(userId, escalatedAt);

        Assert.Equal(1, alert.EscalationLevel);
        Assert.Equal(userId, alert.EscalatedByUserId);
        Assert.Equal(escalatedAt, alert.EscalatedAt);
        Assert.Equal(escalatedAt, alert.UpdatedAt);
    }

    [Fact]
    public void Escalate_ThrowsForResolvedAlert()
    {
        var alert = NewAlert();
        alert.Resolve(UserId.New(), Timestamp(12));

        Assert.Throws<InvalidOperationException>(() => alert.Escalate(UserId.New(), Timestamp(13)));
    }

    private static Alert NewAlert(AlertRuleId? alertRuleId = null) =>
        new(
            AlertId.New(),
            OrganizationId.New(),
            VehicleId.New(),
            VehicleGroupId.New(),
            AlertSourceTypes.GeofenceEvent,
            Guid.NewGuid(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            "FLT-100 entered Depot",
            AlertSeverities.Medium,
            Timestamp(11),
            35.6892,
            51.3890,
            Timestamp(11),
            alertRuleId);

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);
}
