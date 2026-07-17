using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Domain.Telemetry;
using Fleety.Infrastructure.Alerts;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Alerts;

public sealed class AlertReadRepositoryTests
{
    [Fact]
    public async Task ListAsync_ProjectsAlertContextAndAppliesVehicleGroupRestrictions()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var allowedGroup = NewGroup(organizationId, "Allowed");
        var blockedGroup = NewGroup(organizationId, "Blocked");
        var allowedVehicle = NewVehicle(organizationId, allowedGroup.Id, "ALLOW");
        var blockedVehicle = NewVehicle(organizationId, blockedGroup.Id, "BLOCK");
        var geofence = NewGeofence(organizationId, allowedGroup.Id);
        var alertRuleId = AlertRuleId.New();
        var allowedAlert = NewAlert(
            organizationId,
            allowedVehicle.Id,
            allowedGroup.Id,
            geofence.Id,
            "Allowed alert",
            Timestamp(11),
            alertRuleId: alertRuleId);
        var blockedAlert = NewAlert(organizationId, blockedVehicle.Id, blockedGroup.Id, geofence.Id, "Blocked alert", Timestamp(12));

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            allowedGroup,
            blockedGroup,
            allowedVehicle,
            blockedVehicle,
            geofence,
            allowedAlert,
            blockedAlert);
        await database.Context.SaveChangesAsync();

        var results = await database.ReadRepository.ListAsync(
            NewQuery(organizationId.Value, vehicleGroupIds: [allowedGroup.Id.Value]),
            CancellationToken.None);

        var row = Assert.Single(results);
        Assert.Equal(allowedAlert.Id.Value, row.AlertId);
        Assert.Equal(alertRuleId.Value, row.AlertRuleId);
        Assert.Equal("ALLOW", row.PlateNumber);
        Assert.Equal("Depot", row.GeofenceName);
    }

    [Fact]
    public async Task ListAsync_ProjectsAssignmentAndNotes()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var userId = UserId.New();
        var group = NewGroup(organizationId, "Allowed");
        var vehicle = NewVehicle(organizationId, group.Id, "ALLOW");
        var geofence = NewGeofence(organizationId, group.Id);
        var alert = NewAlert(
            organizationId,
            vehicle.Id,
            group.Id,
            geofence.Id,
            "Assigned alert",
            Timestamp(11));
        alert.AssignTo(userId, Timestamp(12));
        alert.Escalate(userId, Timestamp(12));
        alert.AddNote(AlertNoteId.New(), userId, "Driver contacted", Timestamp(13));
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            group,
            vehicle,
            geofence,
            alert);
        await database.Context.SaveChangesAsync();

        var results = await database.ReadRepository.ListAsync(
            NewQuery(organizationId.Value),
            CancellationToken.None);

        var row = Assert.Single(results);
        Assert.Equal(userId.Value, row.AssignedToUserId);
        Assert.Equal(Timestamp(12), row.AssignedAt);
        Assert.Equal(1, row.EscalationLevel);
        Assert.Equal(userId.Value, row.EscalatedByUserId);
        var note = Assert.Single(row.Notes);
        Assert.Equal("Driver contacted", note.Body);
        Assert.Equal(userId.Value, note.AuthorUserId);
    }

    [Fact]
    public async Task AlertRepository_EnforcesSourceIdempotency()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var geofence = NewGeofence(organizationId, group.Id);
        var sourceEventId = Guid.NewGuid();
        var first = NewAlert(organizationId, vehicle.Id, group.Id, geofence.Id, "First", Timestamp(11), sourceEventId);
        var duplicate = NewAlert(organizationId, vehicle.Id, group.Id, geofence.Id, "Duplicate", Timestamp(12), sourceEventId);

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle, geofence, first);
        await database.Context.SaveChangesAsync();
        Assert.True(await database.Repository.ExistsBySourceAsync(
            organizationId,
            AlertSourceTypes.GeofenceEvent,
            sourceEventId,
            CancellationToken.None));

        database.Context.Alerts.Add(duplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => database.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task AlertRepository_FindsActiveAlertsWithinSuppressionWindow()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var geofence = NewGeofence(organizationId, group.Id);
        var alertRuleId = AlertRuleId.New();
        var activeAlert = NewAlert(
            organizationId,
            vehicle.Id,
            group.Id,
            geofence.Id,
            "Active",
            Timestamp(11),
            alertRuleId: alertRuleId);
        var resolvedAlert = NewAlert(
            organizationId,
            vehicle.Id,
            group.Id,
            geofence.Id,
            "Resolved",
            Timestamp(12),
            alertRuleId: alertRuleId);
        resolvedAlert.Resolve(UserId.New(), Timestamp(13));
        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            group,
            vehicle,
            geofence,
            activeAlert,
            resolvedAlert);
        await database.Context.SaveChangesAsync();

        var found = await database.Repository.ExistsActiveWithinSuppressionWindowAsync(
            organizationId,
            alertRuleId,
            vehicle.Id,
            geofence.Id,
            AlertSourceTypes.GeofenceEvent,
            Timestamp(10),
            Timestamp(12),
            CancellationToken.None);
        var outsideWindow = await database.Repository.ExistsActiveWithinSuppressionWindowAsync(
            organizationId,
            alertRuleId,
            vehicle.Id,
            geofence.Id,
            AlertSourceTypes.GeofenceEvent,
            Timestamp(12),
            Timestamp(13),
            CancellationToken.None);

        Assert.True(found);
        Assert.False(outsideWindow);
    }

    [Fact]
    public async Task ListAsync_FiltersByAlertSnapshotVehicleGroupWhenVehicleMovedGroups()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var alertGroup = NewGroup(organizationId, "Alert Group");
        var currentGroup = NewGroup(organizationId, "Current Group");
        var vehicle = NewVehicle(organizationId, currentGroup.Id, "MOVED");
        var geofence = NewGeofence(organizationId, alertGroup.Id);
        var alert = NewAlert(organizationId, vehicle.Id, alertGroup.Id, geofence.Id, "Moved vehicle alert", Timestamp(11));

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            alertGroup,
            currentGroup,
            vehicle,
            geofence,
            alert);
        await database.Context.SaveChangesAsync();

        var visibleToAlertGroup = await database.ReadRepository.ListAsync(
            NewQuery(organizationId.Value, vehicleGroupIds: [alertGroup.Id.Value]),
            CancellationToken.None);
        var visibleByAlertGroupFilter = await database.ReadRepository.ListAsync(
            NewQuery(organizationId.Value, vehicleGroupId: alertGroup.Id.Value),
            CancellationToken.None);
        var hiddenFromCurrentGroup = await database.ReadRepository.ListAsync(
            NewQuery(organizationId.Value, vehicleGroupIds: [currentGroup.Id.Value]),
            CancellationToken.None);

        Assert.Equal(alert.Id.Value, Assert.Single(visibleToAlertGroup).AlertId);
        Assert.Equal(alert.Id.Value, Assert.Single(visibleByAlertGroupFilter).AlertId);
        Assert.Empty(hiddenFromCurrentGroup);
    }

    private static AlertListQuery NewQuery(
        Guid organizationId,
        Guid? vehicleGroupId = null,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null) =>
        new(
            organizationId,
            Status: null,
            VehicleGroupId: vehicleGroupId,
            VehicleId: null,
            SourceType: null,
            From: null,
            To: null,
            Limit: 100,
            VehicleGroupIds: vehicleGroupIds ?? []);

    private static VehicleGroup NewGroup(OrganizationId organizationId, string name) =>
        new(VehicleGroupId.New(), organizationId, name);

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId groupId, string plateNumber) =>
        new(VehicleId.New(), organizationId, groupId, plateNumber);

    private static Geofence NewGeofence(OrganizationId organizationId, VehicleGroupId groupId) =>
        new(
            GeofenceId.New(),
            organizationId,
            "Depot",
            "Operations",
            35.6892,
            51.3890,
            500,
            [groupId]);

    private static Alert NewAlert(
        OrganizationId organizationId,
        VehicleId vehicleId,
        VehicleGroupId vehicleGroupId,
        GeofenceId geofenceId,
        string title,
        DateTimeOffset occurredAt,
        Guid? sourceEventId = null,
        AlertRuleId? alertRuleId = null) =>
        new(
            AlertId.New(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            AlertSourceTypes.GeofenceEvent,
            sourceEventId ?? Guid.NewGuid(),
            geofenceId,
            TelemetryRecordId.New(),
            title,
            AlertSeverities.Medium,
            occurredAt,
            35.6892,
            51.3890,
            occurredAt,
            alertRuleId);

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new AlertRepository(context);
            ReadRepository = new AlertReadRepository(context);
        }

        public FleetyDbContext Context { get; }

        public AlertRepository Repository { get; }

        public AlertReadRepository ReadRepository { get; }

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
