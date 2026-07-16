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

public sealed class GeofenceProcessingRepositoryTests
{
    [Fact]
    public async Task ListActiveForVehicleAsync_ReturnsOnlyActiveGeofencesAssignedToVehicleGroup()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var assignedGroup = NewGroup(organizationId, "Assigned");
        var otherGroup = NewGroup(organizationId, "Other");
        var foreignGroup = NewGroup(otherOrganizationId, "Foreign");
        var vehicle = NewVehicle(organizationId, assignedGroup.Id, "FLT-100");
        var matching = NewGeofence(organizationId, "Depot", assignedGroup.Id);
        var inactive = NewGeofence(organizationId, "Inactive", assignedGroup.Id);
        inactive.ChangeStatus(GeofenceStatuses.Inactive);
        var otherGroupGeofence = NewGeofence(organizationId, "Other Group", otherGroup.Id);
        var foreign = NewGeofence(otherOrganizationId, "Foreign", foreignGroup.Id);

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            new Organization(otherOrganizationId, "Other Org", "UTC"),
            assignedGroup,
            otherGroup,
            foreignGroup,
            vehicle,
            NewVehicle(organizationId, otherGroup.Id, "FLT-200"),
            NewVehicle(otherOrganizationId, foreignGroup.Id, "FLT-300"),
            matching,
            inactive,
            otherGroupGeofence,
            foreign);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListActiveForVehicleAsync(
            organizationId,
            vehicle.Id,
            CancellationToken.None);

        var geofence = Assert.Single(result);
        Assert.Equal(matching.Id, geofence.GeofenceId);
        Assert.Equal(matching.CenterLatitude, geofence.CenterLatitude);
        Assert.Equal(matching.CenterLongitude, geofence.CenterLongitude);
        Assert.Equal(matching.RadiusMeters, geofence.RadiusMeters);
    }

    [Fact]
    public async Task ListActiveForVehicleAsync_ReturnsPolygonVerticesInSequenceOrder()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var assignedGroup = NewGroup(organizationId, "Assigned");
        var vehicle = NewVehicle(organizationId, assignedGroup.Id, "FLT-100");
        var polygon = Geofence.CreatePolygon(
            GeofenceId.New(),
            organizationId,
            "Polygon Yard",
            "Depot",
            [
                new(35.0, 51.0),
                new(35.0, 51.1),
                new(35.1, 51.1),
                new(35.1, 51.0)
            ],
            [assignedGroup.Id]);

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            assignedGroup,
            vehicle,
            polygon);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListActiveForVehicleAsync(
            organizationId,
            vehicle.Id,
            CancellationToken.None);

        var geofence = Assert.Single(result);
        Assert.Equal(polygon.Id, geofence.GeofenceId);
        Assert.Equal(GeofenceShapeTypes.Polygon, geofence.ShapeType);
        Assert.Null(geofence.CenterLatitude);
        Assert.Equal([0, 1, 2, 3], geofence.PolygonVertices.Select(vertex => vertex.Sequence));
    }

    [Fact]
    public async Task AddStateAndEventAsync_PersistsGeofenceProcessingRows()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Assigned");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var geofence = NewGeofence(organizationId, "Depot", group.Id);
        var telemetry = NewTelemetry(organizationId, vehicle.Id);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle, geofence);
        await database.Context.SaveChangesAsync();
        var state = new GeofenceVehicleState(
            organizationId,
            vehicle.Id,
            geofence.Id,
            telemetry.Id,
            telemetry.DeviceTimestamp,
            isInside: true);
        var geofenceEvent = new GeofenceEvent(
            GeofenceEventId.New(),
            organizationId,
            vehicle.Id,
            geofence.Id,
            telemetry.Id,
            GeofenceEventTypes.Entered,
            telemetry.DeviceTimestamp,
            telemetry.Latitude,
            telemetry.Longitude);

        await database.Repository.AddStateAsync(state, CancellationToken.None);
        await database.Repository.AddEventAsync(geofenceEvent, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);

        var persistedState = await database.Repository.GetStateAsync(
            organizationId,
            vehicle.Id,
            geofence.Id,
            CancellationToken.None);
        var persistedEvent = await database.Context.GeofenceEvents.SingleAsync();
        Assert.NotNull(persistedState);
        Assert.True(persistedState.IsInside);
        Assert.Equal(telemetry.Id, persistedState.LastTelemetryRecordId);
        Assert.Equal(GeofenceEventTypes.Entered, persistedEvent.EventType);
        Assert.Equal(telemetry.Id, persistedEvent.SourceTelemetryRecordId);
    }

    [Fact]
    public async Task AddStateAsync_PersistsPendingTransitionState()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Assigned");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var geofence = NewGeofence(organizationId, "Depot", group.Id);
        var telemetry = NewTelemetry(organizationId, vehicle.Id);
        var pendingTelemetryId = TelemetryRecordId.New();
        var pendingAt = telemetry.DeviceTimestamp.AddSeconds(15);
        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle, geofence);
        await database.Context.SaveChangesAsync();
        var state = new GeofenceVehicleState(
            organizationId,
            vehicle.Id,
            geofence.Id,
            telemetry.Id,
            telemetry.DeviceTimestamp,
            isInside: false);
        state.ApplyTelemetry(pendingTelemetryId, pendingAt, observedIsInside: true);

        await database.Repository.AddStateAsync(state, CancellationToken.None);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        var persistedState = await database.Repository.GetStateAsync(
            organizationId,
            vehicle.Id,
            geofence.Id,
            CancellationToken.None);

        Assert.NotNull(persistedState);
        Assert.False(persistedState.IsInside);
        Assert.True(persistedState.PendingIsInside);
        Assert.Equal(pendingTelemetryId, persistedState.PendingTelemetryRecordId);
        Assert.Equal(pendingAt, persistedState.PendingSince);
    }

    private static VehicleGroup NewGroup(OrganizationId organizationId, string name) =>
        new(VehicleGroupId.New(), organizationId, name);

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId groupId, string plateNumber) =>
        new(VehicleId.New(), organizationId, groupId, plateNumber);

    private static Geofence NewGeofence(
        OrganizationId organizationId,
        string name,
        VehicleGroupId groupId) =>
        new(
            GeofenceId.New(),
            organizationId,
            name,
            "Depot",
            35.6892,
            51.3890,
            500,
            [groupId]);

    private static TelemetryRecord NewTelemetry(OrganizationId organizationId, VehicleId vehicleId) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 15, 10, 0, 2, TimeSpan.Zero),
            35.6892,
            51.3890);

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new GeofenceProcessingRepository(context);
        }

        public FleetyDbContext Context { get; }

        public GeofenceProcessingRepository Repository { get; }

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
