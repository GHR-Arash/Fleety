using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Domain.Telemetry;
using Fleety.Infrastructure.Geofences;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Geofences;

public sealed class GeofenceEventHistoryRepositoryTests
{
    [Fact]
    public async Task ListAsync_ProjectsEventContextAndOrdersNewestFirst()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var geofence = NewGeofence(organizationId, "Depot", "Operations", group.Id);
        var older = NewEvent(
            organizationId,
            vehicle.Id,
            geofence.Id,
            GeofenceEventTypes.Entered,
            new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero));
        var newer = NewEvent(
            organizationId,
            vehicle.Id,
            geofence.Id,
            GeofenceEventTypes.Exited,
            new DateTimeOffset(2026, 7, 15, 11, 0, 0, TimeSpan.Zero));

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle, geofence, older, newer);
        await database.Context.SaveChangesAsync();

        var results = await database.Repository.ListAsync(
            NewQuery(organizationId.Value),
            CancellationToken.None);

        Assert.Collection(
            results,
            first =>
            {
                Assert.Equal(newer.Id.Value, first.EventId);
                Assert.Equal(vehicle.Id.Value, first.VehicleId);
                Assert.Equal(group.Id.Value, first.VehicleGroupId);
                Assert.Equal("FLT-100", first.PlateNumber);
                Assert.Equal(geofence.Id.Value, first.GeofenceId);
                Assert.Equal("Depot", first.GeofenceName);
                Assert.Equal("Operations", first.GeofenceCategory);
                Assert.Equal(GeofenceEventTypes.Exited, first.EventType);
                Assert.Equal(newer.SourceTelemetryRecordId.Value, first.SourceTelemetryRecordId);
            },
            second => Assert.Equal(older.Id.Value, second.EventId));
    }

    [Fact]
    public async Task ListAsync_AppliesOrganizationAndVehicleGroupRestrictions()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var allowedGroup = NewGroup(organizationId, "Allowed");
        var blockedGroup = NewGroup(organizationId, "Blocked");
        var foreignGroup = NewGroup(otherOrganizationId, "Foreign");
        var allowedVehicle = NewVehicle(organizationId, allowedGroup.Id, "ALLOW");
        var blockedVehicle = NewVehicle(organizationId, blockedGroup.Id, "BLOCK");
        var foreignVehicle = NewVehicle(otherOrganizationId, foreignGroup.Id, "FOREIGN");
        var allowedGeofence = NewGeofence(organizationId, "Allowed Depot", "Ops", allowedGroup.Id);
        var blockedGeofence = NewGeofence(organizationId, "Blocked Depot", "Ops", blockedGroup.Id);
        var foreignGeofence = NewGeofence(otherOrganizationId, "Foreign Depot", "Ops", foreignGroup.Id);

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            new Organization(otherOrganizationId, "Other Org", "UTC"),
            allowedGroup,
            blockedGroup,
            foreignGroup,
            allowedVehicle,
            blockedVehicle,
            foreignVehicle,
            allowedGeofence,
            blockedGeofence,
            foreignGeofence,
            NewEvent(organizationId, allowedVehicle.Id, allowedGeofence.Id, GeofenceEventTypes.Entered, Timestamp(10)),
            NewEvent(organizationId, blockedVehicle.Id, blockedGeofence.Id, GeofenceEventTypes.Entered, Timestamp(11)),
            NewEvent(otherOrganizationId, foreignVehicle.Id, foreignGeofence.Id, GeofenceEventTypes.Entered, Timestamp(12)));
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(organizationId.Value, vehicleGroupIds: [allowedGroup.Id.Value]),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal("ALLOW", row.PlateNumber);
    }

    [Fact]
    public async Task ListAsync_AppliesRequestedFiltersDateRangeAndLimit()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var otherVehicle = NewVehicle(organizationId, group.Id, "FLT-200");
        var geofence = NewGeofence(organizationId, "Depot", "Operations", group.Id);
        var otherGeofence = NewGeofence(organizationId, "Warehouse", "Operations", group.Id);
        var matching = NewEvent(organizationId, vehicle.Id, geofence.Id, GeofenceEventTypes.Exited, Timestamp(11));

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            group,
            vehicle,
            otherVehicle,
            geofence,
            otherGeofence,
            NewEvent(organizationId, vehicle.Id, geofence.Id, GeofenceEventTypes.Entered, Timestamp(9)),
            matching,
            NewEvent(organizationId, vehicle.Id, geofence.Id, GeofenceEventTypes.Exited, Timestamp(12)),
            NewEvent(organizationId, otherVehicle.Id, geofence.Id, GeofenceEventTypes.Exited, Timestamp(11)),
            NewEvent(organizationId, vehicle.Id, otherGeofence.Id, GeofenceEventTypes.Exited, Timestamp(11)));
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(
                organizationId.Value,
                vehicleId: vehicle.Id.Value,
                vehicleGroupId: group.Id.Value,
                geofenceId: geofence.Id.Value,
                eventType: GeofenceEventTypes.Exited,
                from: Timestamp(10),
                to: Timestamp(11),
                limit: 1),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(matching.Id.Value, row.EventId);
    }

    private static GeofenceEventHistoryQuery NewQuery(
        Guid organizationId,
        Guid? vehicleId = null,
        Guid? vehicleGroupId = null,
        Guid? geofenceId = null,
        string? eventType = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        int limit = 100,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
    {
        return new GeofenceEventHistoryQuery(
            organizationId,
            vehicleId,
            vehicleGroupId,
            geofenceId,
            eventType,
            from,
            to,
            limit,
            vehicleGroupIds ?? []);
    }

    private static VehicleGroup NewGroup(OrganizationId organizationId, string name) =>
        new(VehicleGroupId.New(), organizationId, name);

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId groupId, string plateNumber) =>
        new(VehicleId.New(), organizationId, groupId, plateNumber);

    private static Geofence NewGeofence(
        OrganizationId organizationId,
        string name,
        string category,
        VehicleGroupId groupId) =>
        new(
            GeofenceId.New(),
            organizationId,
            name,
            category,
            35.6892,
            51.3890,
            500,
            [groupId]);

    private static GeofenceEvent NewEvent(
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        string eventType,
        DateTimeOffset occurredAt) =>
        new(
            GeofenceEventId.New(),
            organizationId,
            vehicleId,
            geofenceId,
            TelemetryRecordId.New(),
            eventType,
            occurredAt,
            35.6892,
            51.3890);

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new GeofenceEventHistoryRepository(context);
        }

        public FleetyDbContext Context { get; }

        public GeofenceEventHistoryRepository Repository { get; }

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
