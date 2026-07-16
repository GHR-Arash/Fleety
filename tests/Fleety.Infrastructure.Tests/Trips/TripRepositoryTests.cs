using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Fleety.Infrastructure.Telemetry;
using Fleety.Infrastructure.Trips;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Trips;

public sealed class TripRepositoryTests
{
    [Fact]
    public async Task GetByIdAsync_LoadsTripWithRoutePoints()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var start = NewTelemetry(organizationId, vehicleId, DateTimeOffset.UtcNow.AddMinutes(-10), 35.6892, 51.3890);
        var end = NewTelemetry(organizationId, vehicleId, start.DeviceTimestamp.AddMinutes(10), 35.7000, 51.4100);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(end, isMoving: true);
        database.Context.Trips.Add(trip);
        await database.Context.SaveChangesAsync();

        var result = await database.Trips.GetByIdAsync(organizationId, trip.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.RoutePointCount);
        Assert.Equal(2, result.RoutePoints.Count);
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsRecalculatedRoutePoints()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var start = NewTelemetry(organizationId, vehicleId, DateTimeOffset.UtcNow.AddMinutes(-10), 35.6892, 51.3890);
        var missed = NewTelemetry(organizationId, vehicleId, start.DeviceTimestamp.AddMinutes(5), 35.6950, 51.4000);
        var end = NewTelemetry(organizationId, vehicleId, start.DeviceTimestamp.AddMinutes(10), 35.7000, 51.4100);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(end, isMoving: true);
        database.Context.Trips.Add(trip);
        await database.Context.SaveChangesAsync();

        var persistedTrip = await database.Trips.GetByIdAsync(organizationId, trip.Id, CancellationToken.None);
        persistedTrip!.RecalculateFromTelemetry([start, missed, end]);
        await database.Trips.SaveChangesAsync(CancellationToken.None);

        var routePoints = await database.Context.TripRoutePoints
            .Where(point => point.TripId == trip.Id)
            .OrderBy(point => point.Sequence)
            .ToArrayAsync();
        Assert.Equal([start.Id, missed.Id, end.Id], routePoints.Select(point => point.SourceTelemetryRecordId));
    }

    [Fact]
    public async Task ListByVehicleTimeRangeAsync_ReturnsMatchingTelemetryInTimestampOrder()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var otherVehicleId = VehicleId.New();
        var timestamp = DateTimeOffset.UtcNow.AddMinutes(-10);
        var before = NewTelemetry(organizationId, vehicleId, timestamp.AddMinutes(-1), 35.0, 51.0);
        var later = NewTelemetry(organizationId, vehicleId, timestamp.AddMinutes(2), 35.2, 51.2);
        var earlier = NewTelemetry(organizationId, vehicleId, timestamp.AddMinutes(1), 35.1, 51.1);
        var otherVehicle = NewTelemetry(organizationId, otherVehicleId, timestamp.AddMinutes(1), 35.3, 51.3);
        database.Context.TelemetryRecords.AddRange(before, later, earlier, otherVehicle);
        await database.Context.SaveChangesAsync();

        var result = await database.TelemetryRecords.ListByVehicleTimeRangeAsync(
            organizationId,
            vehicleId,
            timestamp,
            timestamp.AddMinutes(3),
            CancellationToken.None);

        Assert.Equal([earlier.Id, later.Id], result.Select(record => record.Id));
    }

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(1),
            latitude,
            longitude,
            speedKph: 40,
            ignitionOn: true);

    private sealed class TestDatabase(SqliteConnection connection, FleetyDbContext context) : IAsyncDisposable
    {
        public FleetyDbContext Context { get; } = context;

        public TripRepository Trips { get; } = new(context);

        public TelemetryRecordRepository TelemetryRecords { get; } = new(context);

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
