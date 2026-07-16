using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Processing.Trips;

namespace Fleety.Processing.Tests.Trips;

public sealed class TripProcessorTests
{
    [Fact]
    public async Task ApplyTelemetryAsync_StartsTripForMovingTelemetry()
    {
        var repository = new InMemoryTripRepository();
        var processor = NewProcessor(repository);
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var driverId = DriverId.New();

        var trip = await processor.ApplyTelemetryAsync(record, driverId, CancellationToken.None);

        Assert.NotNull(trip);
        Assert.Single(repository.Trips);
        Assert.Equal(driverId, trip.DriverId);
        Assert.Equal(TripStatuses.Active, trip.Status);
        Assert.Equal(1, trip.RoutePointCount);
        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DoesNotStartTripForStoppedTelemetry()
    {
        var repository = new InMemoryTripRepository();
        var processor = NewProcessor(repository);
        var record = NewTelemetryRecord(speedKph: 0, ignitionOn: false);

        var trip = await processor.ApplyTelemetryAsync(record, null, CancellationToken.None);

        Assert.Null(trip);
        Assert.Empty(repository.Trips);
        Assert.Equal(0, repository.SaveChangesCount);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_AppendsPointToActiveTrip()
    {
        var start = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var trip = new Trip(TripId.New(), start);
        var repository = new InMemoryTripRepository([trip]);
        var processor = NewProcessor(repository);
        var next = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddSeconds(30),
            35.69,
            51.40,
            speedKph: 30,
            ignitionOn: true);

        var result = await processor.ApplyTelemetryAsync(next, null, CancellationToken.None);

        Assert.Same(trip, result);
        Assert.Equal(2, trip.RoutePointCount);
        Assert.Equal(next.Id, trip.LastTelemetryRecordId);
        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_ClosesTripAfterStopDuration()
    {
        var start = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var trip = new Trip(TripId.New(), start);
        var repository = new InMemoryTripRepository([trip]);
        var processor = NewProcessor(repository);
        var stopped = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddMinutes(6),
            35.69,
            51.40,
            speedKph: 0,
            ignitionOn: false);

        await processor.ApplyTelemetryAsync(stopped, null, CancellationToken.None);

        Assert.Equal(TripStatuses.Completed, trip.Status);
        Assert.Equal(stopped.DeviceTimestamp, trip.EndedAt);
        Assert.Equal(stopped.Id, trip.EndTelemetryRecordId);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DoesNotDuplicateExistingTelemetry()
    {
        var start = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var trip = new Trip(TripId.New(), start);
        var repository = new InMemoryTripRepository([trip]);
        var processor = NewProcessor(repository);

        await processor.ApplyTelemetryAsync(start, null, CancellationToken.None);

        Assert.Equal(1, trip.RoutePointCount);
        Assert.Equal(0, repository.SaveChangesCount);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_IgnoresOutOfOrderTelemetry()
    {
        var start = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var trip = new Trip(TripId.New(), start);
        var repository = new InMemoryTripRepository([trip]);
        var processor = NewProcessor(repository);
        var older = NewTelemetryRecord(
            start.OrganizationId,
            start.VehicleId,
            start.DeviceTimestamp.AddSeconds(-10),
            35.69,
            51.40,
            speedKph: 42,
            ignitionOn: true);

        await processor.ApplyTelemetryAsync(older, null, CancellationToken.None);

        Assert.Equal(start.Id, trip.LastTelemetryRecordId);
        Assert.Equal(1, trip.RoutePointCount);
        Assert.Equal(0, repository.SaveChangesCount);
    }

    private static TripProcessor NewProcessor(InMemoryTripRepository repository) =>
        new(repository, new TripProcessingOptions());

    private static TelemetryRecord NewTelemetryRecord(
        double speedKph,
        bool ignitionOn) =>
        NewTelemetryRecord(
            OrganizationId.New(),
            VehicleId.New(),
            DateTimeOffset.UtcNow,
            35.6892,
            51.3890,
            speedKph,
            ignitionOn);

    private static TelemetryRecord NewTelemetryRecord(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude,
        double speedKph,
        bool ignitionOn) =>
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
            speedKph: speedKph,
            ignitionOn: ignitionOn);

    private sealed class InMemoryTripRepository(IEnumerable<Trip>? trips = null) : ITripRepository
    {
        public List<Trip> Trips { get; } = trips?.ToList() ?? [];

        public int SaveChangesCount { get; private set; }

        public Task<Trip?> GetByIdAsync(
            OrganizationId organizationId,
            TripId tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.Id == tripId));
        }

        public Task<Trip?> GetActiveByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.VehicleId == vehicleId
                && trip.IsActive));
        }

        public Task AddAsync(Trip trip, CancellationToken cancellationToken)
        {
            Trips.Add(trip);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }
    }
}
