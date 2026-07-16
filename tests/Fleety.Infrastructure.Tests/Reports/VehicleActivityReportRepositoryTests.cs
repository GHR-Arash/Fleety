using Fleety.Application.Reports;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Fleety.Infrastructure.Reports;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Reports;

public sealed class VehicleActivityReportRepositoryTests
{
    [Fact]
    public async Task ListAsync_ProjectsActiveVehicleWithLatestStateAndActiveDriver()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var assignment = new DriverAssignment(
            DriverAssignmentId.New(),
            organizationId,
            vehicle.Id,
            driver.Id,
            new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero));
        var telemetry = NewTelemetry(organizationId, vehicle.Id, new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero));
        var latestState = new LatestVehicleState(
            telemetry,
            LatestVehicleStateStatuses.Moving,
            telemetry.ReceivedAt.AddSeconds(1));

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            group,
            vehicle,
            driver,
            assignment,
            latestState);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(NewQuery(organizationId.Value), CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(vehicle.Id.Value, row.VehicleId);
        Assert.Equal(group.Id.Value, row.VehicleGroupId);
        Assert.Equal("FLT-100", row.PlateNumber);
        Assert.Equal(driver.Id.Value, row.ActiveDriverId);
        Assert.Equal("Jane Driver", row.ActiveDriverName);
        Assert.Equal(LatestVehicleStateStatuses.Moving, row.LatestStatus);
        Assert.Equal(telemetry.DeviceTimestamp, row.LastTelemetryAt);
        Assert.Equal(telemetry.ReceivedAt, row.LastReceivedAt);
        Assert.Equal(0, row.TripCount);
    }

    [Fact]
    public async Task ListAsync_IncludesActiveVehiclesWithoutTripsAndExcludesArchivedVehicles()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var active = NewVehicle(organizationId, group.Id, "ACTIVE");
        var archived = NewVehicle(organizationId, group.Id, "ARCHIVED");
        archived.Archive();

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, active, archived);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(NewQuery(organizationId.Value), CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(active.Id.Value, row.VehicleId);
        Assert.Equal("ACTIVE", row.PlateNumber);
        Assert.Equal(LatestVehicleStateStatuses.Unknown, row.LatestStatus);
        Assert.Equal(0, row.TripCount);
        Assert.Equal(0, row.DistanceMeters);
    }

    [Fact]
    public async Task ListAsync_AppliesOrganizationVehicleGroupClaimsRequestedGroupAndLimit()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var allowedGroup = NewGroup(organizationId, "Allowed");
        var blockedGroup = NewGroup(organizationId, "Blocked");
        var otherGroup = NewGroup(otherOrganizationId, "Other");
        var allowedA = NewVehicle(organizationId, allowedGroup.Id, "ALLOW-A");
        var allowedB = NewVehicle(organizationId, allowedGroup.Id, "ALLOW-B");
        var blocked = NewVehicle(organizationId, blockedGroup.Id, "BLOCK");
        var other = NewVehicle(otherOrganizationId, otherGroup.Id, "OTHER");

        database.Context.AddRange(
            new Organization(organizationId, "Org", "UTC"),
            new Organization(otherOrganizationId, "Other Org", "UTC"),
            allowedGroup,
            blockedGroup,
            otherGroup,
            allowedA,
            allowedB,
            blocked,
            other);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(
                organizationId.Value,
                vehicleGroupId: allowedGroup.Id.Value,
                limit: 1,
                vehicleGroupIds: [allowedGroup.Id.Value]),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal("ALLOW-A", row.PlateNumber);
    }

    [Fact]
    public async Task ListAsync_AggregatesTripsOverlappingPeriod()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var insideTrip = NewTrip(
            organizationId,
            vehicle.Id,
            new DateTimeOffset(2026, 7, 14, 9, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero),
            complete: true);
        var overlappingTrip = NewTrip(
            organizationId,
            vehicle.Id,
            new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 14, 9, 15, 0, TimeSpan.Zero),
            complete: true);
        var activeTrip = NewTrip(
            organizationId,
            vehicle.Id,
            new DateTimeOffset(2026, 7, 14, 10, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 14, 10, 45, 0, TimeSpan.Zero),
            complete: false);
        var outsideTrip = NewTrip(
            organizationId,
            vehicle.Id,
            new DateTimeOffset(2026, 7, 14, 12, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 14, 13, 0, 0, TimeSpan.Zero),
            complete: true);

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle);
        database.Context.Trips.AddRange(insideTrip, overlappingTrip, activeTrip, outsideTrip);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(
                organizationId.Value,
                from: new DateTimeOffset(2026, 7, 14, 9, 0, 0, TimeSpan.Zero),
                to: new DateTimeOffset(2026, 7, 14, 11, 0, 0, TimeSpan.Zero)),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(3, row.TripCount);
        Assert.Equal(2, row.CompletedTripCount);
        Assert.Equal(1, row.ActiveTripCount);
        Assert.Equal(
            insideTrip.RoutePointCount + overlappingTrip.RoutePointCount + activeTrip.RoutePointCount,
            row.RoutePointCount);
        Assert.Equal(insideTrip.DistanceMeters + overlappingTrip.DistanceMeters + activeTrip.DistanceMeters, row.DistanceMeters, precision: 3);
        Assert.Equal(60 * 60, row.DurationSeconds);
    }

    [Fact]
    public async Task ListAsync_UsesStoredTripDistanceWhenNoPeriodFilterIsRequested()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var trip = NewTripWithRoute(
            organizationId,
            vehicle.Id,
            complete: true,
            (new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero), 35.0, 51.00),
            (new DateTimeOffset(2026, 7, 14, 9, 0, 0, TimeSpan.Zero), 35.0, 51.01),
            (new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero), 35.0, 51.02));

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle);
        database.Context.Trips.Add(trip);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(NewQuery(organizationId.Value), CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(trip.DistanceMeters, row.DistanceMeters, precision: 3);
    }

    [Fact]
    public async Task ListAsync_DerivesPeriodDistanceFromInWindowRoutePointSegments()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var trip = NewTripWithRoute(
            organizationId,
            vehicle.Id,
            complete: true,
            (new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero), 35.0, 51.00),
            (new DateTimeOffset(2026, 7, 14, 8, 30, 0, TimeSpan.Zero), 35.0, 51.01),
            (new DateTimeOffset(2026, 7, 14, 9, 15, 0, TimeSpan.Zero), 35.0, 51.02),
            (new DateTimeOffset(2026, 7, 14, 9, 30, 0, TimeSpan.Zero), 35.0, 51.03),
            (new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero), 35.0, 51.04),
            (new DateTimeOffset(2026, 7, 14, 11, 30, 0, TimeSpan.Zero), 35.0, 51.05));
        var expectedDistance =
            CalculateDistanceMeters(35.0, 51.02, 35.0, 51.03)
            + CalculateDistanceMeters(35.0, 51.03, 35.0, 51.04);

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle);
        database.Context.Trips.Add(trip);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(
                organizationId.Value,
                from: new DateTimeOffset(2026, 7, 14, 9, 0, 0, TimeSpan.Zero),
                to: new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero)),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(expectedDistance, row.DistanceMeters, precision: 3);
        Assert.True(row.DistanceMeters < trip.DistanceMeters);
    }

    [Fact]
    public async Task ListAsync_FallsBackToStoredDistanceWhenPeriodHasTooFewRoutePoints()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var trip = NewTripWithRoute(
            organizationId,
            vehicle.Id,
            complete: true,
            (new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero), 35.0, 51.00),
            (new DateTimeOffset(2026, 7, 14, 9, 15, 0, TimeSpan.Zero), 35.0, 51.01),
            (new DateTimeOffset(2026, 7, 14, 11, 0, 0, TimeSpan.Zero), 35.0, 51.02));

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle);
        database.Context.Trips.Add(trip);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(
            NewQuery(
                organizationId.Value,
                from: new DateTimeOffset(2026, 7, 14, 9, 0, 0, TimeSpan.Zero),
                to: new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero)),
            CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal(trip.DistanceMeters, row.DistanceMeters, precision: 3);
    }

    [Fact]
    public async Task ListAsync_IgnoresEndedDriverAssignments()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId, "Primary");
        var vehicle = NewVehicle(organizationId, group.Id, "FLT-100");
        var oldDriver = new Driver(DriverId.New(), organizationId, "Old Driver");
        var assignment = new DriverAssignment(
            DriverAssignmentId.New(),
            organizationId,
            vehicle.Id,
            oldDriver.Id,
            new DateTimeOffset(2026, 7, 14, 8, 0, 0, TimeSpan.Zero));
        assignment.End(new DateTimeOffset(2026, 7, 14, 9, 0, 0, TimeSpan.Zero));

        database.Context.AddRange(new Organization(organizationId, "Org", "UTC"), group, vehicle, oldDriver, assignment);
        await database.Context.SaveChangesAsync();

        var result = await database.Repository.ListAsync(NewQuery(organizationId.Value), CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Null(row.ActiveDriverId);
        Assert.Null(row.ActiveDriverName);
    }

    private static VehicleActivityReportQuery NewQuery(
        Guid organizationId,
        Guid? vehicleGroupId = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        int limit = 500,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
    {
        return new VehicleActivityReportQuery(
            organizationId,
            vehicleGroupId,
            from,
            to,
            limit,
            vehicleGroupIds ?? []);
    }

    private static VehicleGroup NewGroup(OrganizationId organizationId, string name)
    {
        return new VehicleGroup(VehicleGroupId.New(), organizationId, name);
    }

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId groupId, string plateNumber)
    {
        return new Vehicle(VehicleId.New(), organizationId, groupId, plateNumber);
    }

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude = 35.0,
        double longitude = 51.0)
    {
        return new TelemetryRecord(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(2),
            latitude,
            longitude,
            speedKph: 40,
            ignitionOn: true);
    }

    private static Trip NewTrip(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset startedAt,
        DateTimeOffset lastTelemetryAt,
        bool complete)
    {
        var start = NewTelemetry(organizationId, vehicleId, startedAt, 35.0, 51.0);
        var last = NewTelemetry(organizationId, vehicleId, lastTelemetryAt, 35.0, 51.01);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(last, isMoving: true);

        if (complete)
        {
            trip.End(last);
        }

        return trip;
    }

    private static Trip NewTripWithRoute(
        OrganizationId organizationId,
        VehicleId vehicleId,
        bool complete,
        params (DateTimeOffset Timestamp, double Latitude, double Longitude)[] points)
    {
        if (points.Length == 0)
        {
            throw new ArgumentException("At least one route point is required.", nameof(points));
        }

        var start = NewTelemetry(organizationId, vehicleId, points[0].Timestamp, points[0].Latitude, points[0].Longitude);
        var trip = new Trip(TripId.New(), start);

        foreach (var point in points.Skip(1))
        {
            trip.ApplyTelemetry(
                NewTelemetry(organizationId, vehicleId, point.Timestamp, point.Latitude, point.Longitude),
                isMoving: true);
        }

        if (complete)
        {
            var last = points[^1];
            trip.End(NewTelemetry(organizationId, vehicleId, last.Timestamp, last.Latitude, last.Longitude));
        }

        return trip;
    }

    private static double CalculateDistanceMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusMeters = 6_371_000;
        var dLat = ToRadians(latitude2 - latitude1);
        var dLon = ToRadians(longitude2 - longitude1);
        var lat1 = ToRadians(latitude1);
        var lat2 = ToRadians(latitude2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusMeters * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new VehicleActivityReportRepository(context);
        }

        public FleetyDbContext Context { get; }

        public VehicleActivityReportRepository Repository { get; }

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
