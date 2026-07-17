using Fleety.Application.Alerts;
using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Tests.Alerts;

public sealed class AlertActionServiceTests
{
    [Fact]
    public async Task AcknowledgeAsync_UpdatesAuthorizedAlertAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var alert = NewAlert(organizationId, vehicleGroupId);
        var repository = new InMemoryAlertRepository([alert]);
        var readRepository = new InMemoryAlertReadRepository(repository.Alerts);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            readRepository,
            audit);

        var result = await service.AcknowledgeAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertStatuses.Acknowledged, result.Value.Status);
        Assert.Equal(AlertStatuses.Acknowledged, alert.Status);
        var auditRecord = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.AlertAcknowledged, auditRecord.Action);
        Assert.Equal(AuditTargetTypes.Alert, auditRecord.TargetType);
        Assert.Equal(alert.Id.Value, auditRecord.TargetId);
        Assert.Equal(1, audit.SaveChangesCallCount);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId, [Guid.NewGuid()]),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            new CapturingAuditWriter());

        var result = await service.ResolveAsync(alert.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Equal(AlertStatuses.Open, alert.Status);
    }

    [Fact]
    public async Task AcknowledgeAsync_ReturnsConflictForResolvedAlertWithoutAudit()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        alert.Resolve(UserId.New(), Timestamp(12));
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.AcknowledgeAsync(alert.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
        Assert.Equal(AlertStatuses.Resolved, alert.Status);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AcknowledgeAsync_DoesNotWriteAuditForAlreadyAcknowledgedAlert()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        alert.Acknowledge(UserId.New(), Timestamp(12));
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.AcknowledgeAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertStatuses.Acknowledged, result.Value.Status);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task ResolveAsync_DoesNotWriteAuditForAlreadyResolvedAlert()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        alert.Resolve(UserId.New(), Timestamp(12));
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.ResolveAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertStatuses.Resolved, result.Value.Status);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AssignToMeAsync_AssignsAuthorizedAlertAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var currentOrganization = new TestOrganizationContext(organizationId);
        var service = new AlertActionService(
            currentOrganization,
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.AssignToMeAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(currentOrganization.UserId.Value, result.Value.AssignedToUserId);
        Assert.Equal(currentOrganization.UserId, alert.AssignedToUserId);
        Assert.Equal(AuditActions.AlertAssigned, Assert.Single(audit.Records).Action);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AssignAsync_AssignsSelectedActiveUserAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var assigneeId = UserId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit,
            new InMemoryAlertAssigneeRepository([new AlertAssigneeDto(assigneeId.Value, "Dispatcher", "dispatcher@example.test")]));

        var result = await service.AssignAsync(alert.Id.Value, assigneeId.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(assigneeId.Value, result.Value.AssignedToUserId);
        Assert.Equal(assigneeId, alert.AssignedToUserId);
        Assert.Equal(AuditActions.AlertAssigned, Assert.Single(audit.Records).Action);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AssignAsync_ReturnsNotFoundForUnknownAssignee()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit,
            new InMemoryAlertAssigneeRepository());

        var result = await service.AssignAsync(alert.Id.Value, Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Null(alert.AssignedToUserId);
        Assert.Empty(audit.Records);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task UnassignAsync_RemovesAssignmentAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        alert.AssignTo(UserId.New(), Timestamp(12));
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.UnassignAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.AssignedToUserId);
        Assert.Null(alert.AssignedToUserId);
        Assert.Equal(AuditActions.AlertUnassigned, Assert.Single(audit.Records).Action);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AddNoteAsync_AddsNoteAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var currentOrganization = new TestOrganizationContext(organizationId);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            currentOrganization,
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.AddNoteAsync(alert.Id.Value, " Driver contacted ");

        Assert.True(result.IsSuccess);
        var note = Assert.Single(result.Value.Notes);
        Assert.Equal("Driver contacted", note.Body);
        Assert.Equal(currentOrganization.UserId.Value, note.AuthorUserId);
        Assert.Equal(AuditActions.AlertNoteAdded, Assert.Single(audit.Records).Action);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task AddNoteAsync_ReturnsValidationForBlankNote()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            new CapturingAuditWriter());

        var result = await service.AddNoteAsync(alert.Id.Value, "   ");

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
        Assert.Empty(alert.Notes);
    }

    [Fact]
    public async Task EscalateAsync_EscalatesAuthorizedAlertAndWritesAudit()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        var repository = new InMemoryAlertRepository([alert]);
        var currentOrganization = new TestOrganizationContext(organizationId);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            currentOrganization,
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.EscalateAsync(alert.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.EscalationLevel);
        Assert.Equal(currentOrganization.UserId.Value, result.Value.EscalatedByUserId);
        Assert.Equal(AuditActions.AlertEscalated, Assert.Single(audit.Records).Action);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task EscalateAsync_ReturnsConflictForResolvedAlert()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New());
        alert.Resolve(UserId.New(), Timestamp(12));
        var repository = new InMemoryAlertRepository([alert]);
        var audit = new CapturingAuditWriter();
        var service = new AlertActionService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryAlertReadRepository(repository.Alerts),
            audit);

        var result = await service.EscalateAsync(alert.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
        Assert.Equal(0, audit.SaveChangesCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    private static Alert NewAlert(OrganizationId organizationId, VehicleGroupId vehicleGroupId) =>
        new(
            AlertId.New(),
            organizationId,
            VehicleId.New(),
            vehicleGroupId,
            AlertSourceTypes.GeofenceEvent,
            Guid.NewGuid(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            "Alert",
            AlertSeverities.Medium,
            Timestamp(11),
            35,
            51,
            Timestamp(11));

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.Dispatcher];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds ?? [];
    }

    private sealed class InMemoryAlertRepository(IEnumerable<Alert> alerts) : IAlertRepository
    {
        public List<Alert> Alerts { get; } = alerts.ToList();

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(Alert alert, CancellationToken cancellationToken)
        {
            Alerts.Add(alert);
            return Task.CompletedTask;
        }

        public Task<Alert?> GetByIdAsync(OrganizationId organizationId, AlertId alertId, CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.SingleOrDefault(alert => alert.OrganizationId == organizationId && alert.Id == alertId));

        public Task<bool> ExistsBySourceAsync(OrganizationId organizationId, string sourceType, Guid sourceEventId, CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.Any(alert =>
                alert.OrganizationId == organizationId
                && alert.SourceType == sourceType
                && alert.SourceEventId == sourceEventId));

        public Task<bool> ExistsActiveWithinSuppressionWindowAsync(
            OrganizationId organizationId,
            AlertRuleId alertRuleId,
            VehicleId vehicleId,
            GeofenceId? geofenceId,
            string sourceType,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryAlertReadRepository(List<Alert> alerts) : IAlertReadRepository
    {
        public Task<IReadOnlyCollection<AlertReadModel>> ListAsync(AlertListQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertReadModel>>(
                alerts.Select(ToReadModel).ToArray());

        public Task<AlertReadModel?> GetAsync(Guid organizationId, Guid alertId, CancellationToken cancellationToken) =>
            Task.FromResult(alerts
                .Where(alert => alert.OrganizationId.Value == organizationId && alert.Id.Value == alertId)
                .Select(ToReadModel)
                .SingleOrDefault());

        private static AlertReadModel ToReadModel(Alert alert) =>
            new(
                alert.Id.Value,
                alert.OrganizationId.Value,
                alert.VehicleId.Value,
                alert.VehicleGroupId.Value,
                "FLT-100",
                alert.GeofenceId?.Value,
                "Depot",
                "Operations",
                alert.SourceType,
                alert.SourceEventId,
                alert.AlertRuleId?.Value,
                alert.SourceTelemetryRecordId?.Value,
                alert.Title,
                alert.Severity,
                alert.Status,
                alert.OccurredAt,
                alert.Latitude,
                alert.Longitude,
                alert.CreatedAt,
                alert.UpdatedAt,
                alert.AcknowledgedAt,
                alert.AcknowledgedByUserId?.Value,
                alert.ResolvedAt,
                alert.ResolvedByUserId?.Value,
                alert.AssignedToUserId?.Value,
                alert.AssignedAt,
                alert.EscalationLevel,
                alert.EscalatedAt,
                alert.EscalatedByUserId?.Value,
                alert.Notes
                    .Select(note => new AlertNoteReadModel(
                        note.Id.Value,
                        note.AuthorUserId.Value,
                        note.Body,
                        note.CreatedAt))
                    .ToArray());
    }

    private sealed class InMemoryAlertAssigneeRepository(
        IEnumerable<AlertAssigneeDto>? assignees = null)
        : IAlertAssigneeRepository
    {
        private readonly List<AlertAssigneeDto> assignees = assignees?.ToList() ?? [];

        public Task<IReadOnlyCollection<AlertAssigneeDto>> ListActiveAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertAssigneeDto>>(assignees.ToArray());

        public Task<bool> ExistsActiveAsync(
            OrganizationId organizationId,
            UserId userId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignees.Any(assignee => assignee.UserId == userId.Value));
    }

    private sealed class CapturingAuditWriter : IAuditWriter
    {
        public List<CapturedAuditRecord> Records { get; } = [];

        public int SaveChangesCallCount { get; private set; }

        public Task RecordAsync(string action, string targetType, Guid targetId, IReadOnlyDictionary<string, object?> metadata, CancellationToken cancellationToken)
        {
            Records.Add(new CapturedAuditRecord(action, targetType, targetId, metadata));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed record CapturedAuditRecord(
        string Action,
        string TargetType,
        Guid TargetId,
        IReadOnlyDictionary<string, object?> Metadata);
}
