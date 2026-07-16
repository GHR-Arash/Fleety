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
