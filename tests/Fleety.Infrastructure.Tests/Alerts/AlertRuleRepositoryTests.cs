using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Infrastructure.Alerts;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Alerts;

public sealed class AlertRuleRepositoryTests
{
    [Fact]
    public async Task Repository_PersistsRuleWithVehicleGroupAssignments()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var rule = NewRule(organizationId, [group.Id]);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group);

        await database.Repository.AddAsync(rule, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        var loaded = await database.Repository.GetByIdAsync(organizationId, rule.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal("Depot crossings", loaded.Name);
        Assert.Equal(group.Id, Assert.Single(loaded.VehicleGroupAssignments).VehicleGroupId);
    }

    [Fact]
    public async Task Repository_PersistsOverspeedThreshold()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var rule = NewOverspeedRule(organizationId, [group.Id], speedThresholdKph: 95);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group);

        await database.Repository.AddAsync(rule, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        var loaded = await database.Repository.GetByIdAsync(organizationId, rule.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(AlertRuleTypes.Overspeed, loaded.RuleType);
        Assert.Equal(95, loaded.SpeedThresholdKph);
    }

    [Fact]
    public async Task Repository_PersistsIdleThreshold()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var rule = NewIdleRule(organizationId, [group.Id], idleThresholdSeconds: 900);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group);

        await database.Repository.AddAsync(rule, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        var loaded = await database.Repository.GetByIdAsync(organizationId, rule.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(AlertRuleTypes.Idle, loaded.RuleType);
        Assert.Equal(900, loaded.IdleThresholdSeconds);
    }

    [Fact]
    public async Task Repository_PersistsOfflineThreshold()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var rule = NewOfflineRule(organizationId, [group.Id], offlineThresholdSeconds: 1800);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group);

        await database.Repository.AddAsync(rule, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        var loaded = await database.Repository.GetByIdAsync(organizationId, rule.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(AlertRuleTypes.Offline, loaded.RuleType);
        Assert.Equal(1800, loaded.OfflineThresholdSeconds);
    }

    [Fact]
    public async Task ListNonArchivedByOrganizationAsync_ExcludesOtherOrganizationsAndArchivedRules()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), otherOrganizationId, "Other");
        var active = NewRule(organizationId, [group.Id], "Active");
        var archived = NewRule(organizationId, [group.Id], "Archived");
        archived.Archive();
        var other = NewRule(otherOrganizationId, [otherGroup.Id], "Other");
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            new Organization(otherOrganizationId, "Other Org", "UTC"),
            group,
            otherGroup,
            active,
            archived,
            other);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListNonArchivedByOrganizationAsync(
            organizationId,
            CancellationToken.None);

        Assert.Equal(active.Id, Assert.Single(results).Id);
    }

    [Fact]
    public async Task ListActiveGeofenceRulesForVehicleGroupAsync_ReturnsOnlyActiveRulesForGroup()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var targetGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var otherOrganizationGroup = new VehicleGroup(VehicleGroupId.New(), otherOrganizationId, "Other");
        var active = NewRule(organizationId, [targetGroup.Id], "Active");
        var inactive = NewRule(organizationId, [targetGroup.Id], "Inactive");
        inactive.ChangeStatus(AlertRuleStatuses.Inactive);
        var archived = NewRule(organizationId, [targetGroup.Id], "Archived");
        archived.Archive();
        var wrongGroup = NewRule(organizationId, [otherGroup.Id], "Wrong group");
        var wrongOrganization = NewRule(otherOrganizationId, [otherOrganizationGroup.Id], "Wrong org");
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            new Organization(otherOrganizationId, "Other Org", "UTC"),
            targetGroup,
            otherGroup,
            otherOrganizationGroup,
            active,
            inactive,
            archived,
            wrongGroup,
            wrongOrganization);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListActiveGeofenceRulesForVehicleGroupAsync(
            organizationId,
            targetGroup.Id,
            CancellationToken.None);

        Assert.Equal(active.Id, Assert.Single(results).Id);
    }

    [Fact]
    public async Task ListActiveOverspeedRulesForVehicleGroupAsync_ReturnsOnlyActiveOverspeedRulesForGroup()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var targetGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var active = NewOverspeedRule(organizationId, [targetGroup.Id], "Active");
        var inactive = NewOverspeedRule(organizationId, [targetGroup.Id], "Inactive");
        inactive.ChangeStatus(AlertRuleStatuses.Inactive);
        var wrongType = NewRule(organizationId, [targetGroup.Id], "Geofence");
        var wrongGroup = NewOverspeedRule(organizationId, [otherGroup.Id], "Wrong group");
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            targetGroup,
            otherGroup,
            active,
            inactive,
            wrongType,
            wrongGroup);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListActiveOverspeedRulesForVehicleGroupAsync(
            organizationId,
            targetGroup.Id,
            CancellationToken.None);

        Assert.Equal(active.Id, Assert.Single(results).Id);
    }

    [Fact]
    public async Task ListActiveIdleRulesForVehicleGroupAsync_ReturnsOnlyActiveIdleRulesForGroup()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var targetGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var active = NewIdleRule(organizationId, [targetGroup.Id], "Active");
        var inactive = NewIdleRule(organizationId, [targetGroup.Id], "Inactive");
        inactive.ChangeStatus(AlertRuleStatuses.Inactive);
        var wrongType = NewOverspeedRule(organizationId, [targetGroup.Id], "Overspeed");
        var wrongGroup = NewIdleRule(organizationId, [otherGroup.Id], "Wrong group");
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            targetGroup,
            otherGroup,
            active,
            inactive,
            wrongType,
            wrongGroup);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListActiveIdleRulesForVehicleGroupAsync(
            organizationId,
            targetGroup.Id,
            CancellationToken.None);

        Assert.Equal(active.Id, Assert.Single(results).Id);
    }

    [Fact]
    public async Task ListActiveOfflineRulesForVehicleGroupAsync_ReturnsOnlyActiveOfflineRulesForGroup()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var targetGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var active = NewOfflineRule(organizationId, [targetGroup.Id], "Active");
        var inactive = NewOfflineRule(organizationId, [targetGroup.Id], "Inactive");
        inactive.ChangeStatus(AlertRuleStatuses.Inactive);
        var wrongType = NewIdleRule(organizationId, [targetGroup.Id], "Idle");
        var wrongGroup = NewOfflineRule(organizationId, [otherGroup.Id], "Wrong group");
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            targetGroup,
            otherGroup,
            active,
            inactive,
            wrongType,
            wrongGroup);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListActiveOfflineRulesForVehicleGroupAsync(
            organizationId,
            targetGroup.Id,
            CancellationToken.None);

        Assert.Equal(active.Id, Assert.Single(results).Id);
    }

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

    private static AlertRule NewOverspeedRule(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        string name = "High speed",
        double speedThresholdKph = 90) =>
        new(
            AlertRuleId.New(),
            organizationId,
            name,
            AlertRuleTypes.Overspeed,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            vehicleGroupIds,
            speedThresholdKph);

    private static AlertRule NewIdleRule(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        string name = "Long idle",
        int idleThresholdSeconds = 900) =>
        new(
            AlertRuleId.New(),
            organizationId,
            name,
            AlertRuleTypes.Idle,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            vehicleGroupIds,
            idleThresholdSeconds: idleThresholdSeconds);

    private static AlertRule NewOfflineRule(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        string name = "Vehicle offline",
        int offlineThresholdSeconds = 1800) =>
        new(
            AlertRuleId.New(),
            organizationId,
            name,
            AlertRuleTypes.Offline,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            vehicleGroupIds,
            offlineThresholdSeconds: offlineThresholdSeconds);

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new AlertRuleRepository(context);
        }

        public FleetyDbContext Context { get; }

        public AlertRuleRepository Repository { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<FleetyDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new FleetyDbContext(options);
            await context.Database.EnsureCreatedAsync();

            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
