using Fleety.Application.Dashboard;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Organizations;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Dashboard;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Dashboard;

public sealed class DashboardSummaryRepositoryTests
{
    [Fact]
    public async Task GetSummaryAsync_AggregatesAuthorizedFleetTripsAlertsAndDrivers()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var movingVehicle = NewVehicle(organizationId, group.Id, "MOVING");
        var idleVehicle = NewVehicle(organizationId, group.Id, "IDLE");
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var now = new DateTimeOffset(2026, 7, 17, 12, 0, 0, TimeSpan.Zero);
        var movingTelemetry = NewTelemetry(organizationId, movingVehicle.Id, now.AddMinutes(-5));
        var idleTelemetry = NewTelemetry(organizationId, idleVehicle.Id, now.AddMinutes(-30));
        var movingState = new LatestVehicleState(movingTelemetry, LatestVehicleStateStatuses.Moving, now);
        var idleState = new LatestVehicleState(idleTelemetry, LatestVehicleStateStatuses.Idle, now);
        var activeTrip = NewTrip(organizationId, movingVehicle.Id, now.AddHours(-1), now.AddMinutes(-10), complete: false);
        var completedTrip = NewTrip(organizationId, idleVehicle.Id, now.AddHours(-3), now.AddHours(-2), complete: true);
        var maintenancePlan = new MaintenancePlan(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            null,
            180,
            null,
            null,
            [group.Id]);
        var dueMaintenance = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            maintenancePlan.Id,
            movingVehicle.Id,
            group.Id,
            now.AddHours(-2),
            "Due service");
        var alert = new Alert(
            AlertId.New(),
            organizationId,
            movingVehicle.Id,
            group.Id,
            AlertSourceTypes.TelemetryOverspeed,
            Guid.NewGuid(),
            geofenceId: null,
            sourceTelemetryRecordId: null,
            "Overspeed",
            AlertSeverities.High,
            now.AddMinutes(-15),
            null,
            null,
            now.AddMinutes(-15));
        alert.Escalate(UserId.New(), now.AddMinutes(-10));

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            group,
            movingVehicle,
            idleVehicle,
            driver,
            new DriverAssignment(DriverAssignmentId.New(), organizationId, movingVehicle.Id, driver.Id, now.AddHours(-4)),
            movingState,
            idleState,
            activeTrip,
            completedTrip,
            maintenancePlan,
            dueMaintenance,
            alert);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.GetSummaryAsync(
            NewQuery(organizationId.Value, now.AddHours(-4), now, now),
            CancellationToken.None);

        Assert.Equal(2, Metric(result, "vehicles"));
        Assert.Equal(1, Metric(result, "activeTrips"));
        Assert.Equal(1, Metric(result, "openAlerts"));
        Assert.Equal(1, Metric(result, "activeDrivers"));
        Assert.Equal(1, Metric(result, "maintenanceDue"));
        Assert.Equal(50, Metric(result, "utilization"));
        Assert.Equal(1800, Metric(result, "idleTime"));
        Assert.Equal(1, result.Trips.ActiveTrips);
        Assert.Equal(1, result.Trips.CompletedTrips);
        Assert.Equal(1, result.Alerts.OpenAlerts);
        Assert.Equal(1, result.Alerts.EscalatedAlerts);
        Assert.Equal(1, result.Maintenance.DueCount);
        Assert.Equal(1, result.Maintenance.UnavailableVehicleCount);
        Assert.Contains(result.FleetStatus, status => status.Status == LatestVehicleStateStatuses.Moving && status.Count == 1);
        Assert.Contains(result.FleetStatus, status => status.Status == LatestVehicleStateStatuses.Idle && status.Count == 1);
    }

    [Fact]
    public async Task GetSummaryAsync_AppliesVehicleGroupScope()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var allowedGroup = NewGroup(organizationId, "Allowed");
        var blockedGroup = NewGroup(organizationId, "Blocked");
        var allowedVehicle = NewVehicle(organizationId, allowedGroup.Id, "ALLOWED");
        var blockedVehicle = NewVehicle(organizationId, blockedGroup.Id, "BLOCKED");

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            allowedGroup,
            blockedGroup,
            allowedVehicle,
            blockedVehicle);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.GetSummaryAsync(
            NewQuery(
                organizationId.Value,
                new DateTimeOffset(2026, 7, 17, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 7, 17, 23, 59, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 7, 17, 12, 0, 0, TimeSpan.Zero),
                vehicleGroupIds: [allowedGroup.Id.Value]),
            CancellationToken.None);

        Assert.Equal(1, Metric(result, "vehicles"));
        Assert.Single(result.FleetStatus);
        Assert.Equal(LatestVehicleStateStatuses.Unknown, result.FleetStatus.Single().Status);
    }

    private static decimal Metric(DashboardSummaryDto summary, string key) =>
        summary.Metrics.Single(metric => metric.Key == key).Value;

    private static DashboardSummaryQuery NewQuery(
        Guid organizationId,
        DateTimeOffset from,
        DateTimeOffset to,
        DateTimeOffset evaluatedAt,
        Guid? vehicleGroupId = null,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null) =>
        new(
            organizationId,
            vehicleGroupId,
            from,
            to,
            evaluatedAt,
            vehicleGroupIds ?? []);

    private static VehicleGroup NewGroup(OrganizationId organizationId, string name) =>
        new(VehicleGroupId.New(), organizationId, name);

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId groupId, string plateNumber) =>
        new(VehicleId.New(), organizationId, groupId, plateNumber);

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(1),
            35.7,
            51.4,
            speedKph: 42);

    private static Trip NewTrip(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset startedAt,
        DateTimeOffset lastTelemetryAt,
        bool complete)
    {
        var start = NewTelemetry(organizationId, vehicleId, startedAt);
        var trip = new Trip(TripId.New(), start);
        var end = NewTelemetry(organizationId, vehicleId, lastTelemetryAt);
        trip.ApplyTelemetry(end, isMoving: true);
        if (complete)
        {
            trip.End(end);
        }

        return trip;
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new DashboardSummaryRepository(context);
        }

        public FleetyDbContext Context { get; }

        public DashboardSummaryRepository Repository { get; }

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
