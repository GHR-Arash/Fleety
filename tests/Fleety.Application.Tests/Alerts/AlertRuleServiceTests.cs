using Fleety.Application.Alerts;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Alerts;

public sealed class AlertRuleServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesRuleForAccessibleVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var repository = new InMemoryAlertRuleRepository();
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(NewCreateRequest([group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal("Depot crossings", result.Value.Name);
        Assert.Null(result.Value.SpeedThresholdKph);
        Assert.Equal(group.Id.Value, Assert.Single(result.Value.VehicleGroupIds));
        Assert.Single(repository.AlertRules);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAsync_CreatesOverspeedRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var repository = new InMemoryAlertRuleRepository();
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new CreateAlertRuleRequest(
            "High speed",
            AlertRuleTypes.Overspeed,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            90,
            null,
            null,
            300,
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertRuleTypes.Overspeed, result.Value.RuleType);
        Assert.Equal(90, result.Value.SpeedThresholdKph);
    }

    [Fact]
    public async Task CreateAsync_CreatesIdleRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId),
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new CreateAlertRuleRequest(
            "Long idle",
            AlertRuleTypes.Idle,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            null,
            900,
            null,
            300,
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertRuleTypes.Idle, result.Value.RuleType);
        Assert.Equal(900, result.Value.IdleThresholdSeconds);
        Assert.Null(result.Value.SpeedThresholdKph);
    }

    [Fact]
    public async Task CreateAsync_CreatesOfflineRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId),
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new CreateAlertRuleRequest(
            "Vehicle offline",
            AlertRuleTypes.Offline,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            null,
            null,
            1800,
            300,
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertRuleTypes.Offline, result.Value.RuleType);
        Assert.Equal(1800, result.Value.OfflineThresholdSeconds);
        Assert.Null(result.Value.SpeedThresholdKph);
        Assert.Null(result.Value.IdleThresholdSeconds);
    }

    [Fact]
    public async Task CreateAsync_ReturnsNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = VehicleGroupId.New();
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId, [allowedGroup.Value]),
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([blockedGroup]));

        var result = await service.CreateAsync(NewCreateRequest([blockedGroup.Id.Value]));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_NarrowsRulesByRestrictedVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = VehicleGroupId.New();
        var blockedGroup = VehicleGroupId.New();
        var allowed = NewRule(organizationId, [allowedGroup], "Allowed");
        var blocked = NewRule(organizationId, [blockedGroup], "Blocked");
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId, [allowedGroup.Value]),
            new InMemoryAlertRuleRepository([allowed, blocked]),
            new InMemoryVehicleGroupRepository([]));

        var results = await service.ListAsync();

        var result = Assert.Single(results);
        Assert.Equal(allowed.Id.Value, result.Id);
    }

    [Fact]
    public async Task ChangeStatusAsync_ChangesRuleStatus()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var rule = NewRule(organizationId, [group.Id]);
        var repository = new InMemoryAlertRuleRepository([rule]);
        var service = new AlertRuleService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.ChangeStatusAsync(
            new ChangeAlertRuleStatusRequest(rule.Id.Value, AlertRuleStatuses.Inactive));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertRuleStatuses.Inactive, result.Value.Status);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    private static CreateAlertRuleRequest NewCreateRequest(IReadOnlyCollection<Guid> vehicleGroupIds) =>
        new(
            "Depot crossings",
            AlertRuleTypes.GeofenceEvent,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            null,
            null,
            null,
            300,
            vehicleGroupIds);

    private static AlertRule NewRule(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        string name = "Depot crossings") =>
        new(
            AlertRuleId.New(),
            organizationId,
            name,
            AlertRuleTypes.GeofenceEvent,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            vehicleGroupIds);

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

    private sealed class InMemoryAlertRuleRepository(IEnumerable<AlertRule>? alertRules = null) : IAlertRuleRepository
    {
        public List<AlertRule> AlertRules { get; } = alertRules?.ToList() ?? [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken)
        {
            AlertRules.Add(alertRule);
            return Task.CompletedTask;
        }

        public Task<AlertRule?> GetByIdAsync(OrganizationId organizationId, AlertRuleId alertRuleId, CancellationToken cancellationToken) =>
            Task.FromResult(AlertRules.SingleOrDefault(rule => rule.OrganizationId == organizationId && rule.Id == alertRuleId));

        public Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule => rule.OrganizationId == organizationId && !rule.IsArchived)
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.GeofenceEvent
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Overspeed
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Idle
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Offline
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> vehicleGroups) : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> vehicleGroups = vehicleGroups.ToList();

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<VehicleGroup?> GetByIdAsync(OrganizationId organizationId, VehicleGroupId vehicleGroupId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicleGroups.SingleOrDefault(group =>
                group.OrganizationId == organizationId && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(vehicleGroups
                .Where(group => group.OrganizationId == organizationId)
                .ToArray());

        public Task<bool> ExistsByNameAsync(OrganizationId organizationId, string name, VehicleGroupId? excludeVehicleGroupId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
