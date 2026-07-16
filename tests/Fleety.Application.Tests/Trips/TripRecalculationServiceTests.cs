using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Telemetry;
using Fleety.Domain.Fleet;
using Fleety.Application.Trips;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;

namespace Fleety.Application.Tests.Trips;

public sealed class TripRecalculationServiceTests
{
    [Fact]
    public async Task RecalculateAsync_RebuildsTripFromTelemetryAndReturnsUpdatedDetail()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = Guid.NewGuid();
        var vehicleId = VehicleId.New();
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var start = NewTelemetry(organizationId, vehicleId, startedAt, 35.6892, 51.3890);
        var missed = NewTelemetry(organizationId, vehicleId, startedAt.AddMinutes(5), 35.6910, 51.3950);
        var end = NewTelemetry(organizationId, vehicleId, startedAt.AddMinutes(10), 35.6940, 51.4020);
        var trip = new Trip(TripId.New(), start);
        trip.ApplyTelemetry(end, isMoving: true);
        var history = new InMemoryTripHistoryRepository(() => [NewTripRow(trip, vehicleGroupId, "RECALC-1")]);
        var service = NewService(
            organizationId,
            history,
            new InMemoryTripRepository([trip]),
            new InMemoryTelemetryRecordRepository([start, missed, end]));

        var result = await service.RecalculateAsync(trip.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(trip.Id.Value, result.Value.TripId);
        Assert.Equal("RECALC-1", result.Value.Trip.Vehicle.PlateNumber);
        Assert.Equal(3, result.Value.Trip.RoutePointCount);
        Assert.Equal(3, trip.RoutePointCount);
        Assert.Contains(trip.RoutePoints, point => point.SourceTelemetryRecordId == missed.Id);
    }

    [Fact]
    public async Task RecalculateAsync_WritesAuditRecord()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = Guid.NewGuid();
        var vehicleId = VehicleId.New();
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var start = NewTelemetry(organizationId, vehicleId, startedAt, 35.6892, 51.3890);
        var end = NewTelemetry(organizationId, vehicleId, startedAt.AddMinutes(10), 35.6940, 51.4020);
        var persistedTrip = new Trip(TripId.New(), start);
        persistedTrip.ApplyTelemetry(end, isMoving: true);
        persistedTrip.End(end);
        var trip = NewTripRow(persistedTrip, vehicleGroupId);
        var audit = new CapturingAuditWriter();
        var service = NewService(
            organizationId,
            new InMemoryTripHistoryRepository([trip]),
            new InMemoryTripRepository([persistedTrip]),
            new InMemoryTelemetryRecordRepository([start, end]),
            audit: audit);

        var result = await service.RecalculateAsync(trip.TripId);

        Assert.True(result.IsSuccess);
        var record = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.TripRecalculationRequested, record.Action);
        Assert.Equal(AuditTargetTypes.Trip, record.TargetType);
        Assert.Equal(trip.TripId, record.TargetId);
        Assert.Equal(trip.VehicleId, record.Metadata["vehicleId"]);
        Assert.Equal(vehicleGroupId, record.Metadata["vehicleGroupId"]);
        Assert.Equal(TripStatuses.Completed, record.Metadata["status"]);
        Assert.Equal(trip.RoutePointCount, record.Metadata["routePointCount"]);
        Assert.Equal(1, audit.SaveChangesCallCount);
    }

    [Fact]
    public async Task RecalculateAsync_ReturnsNotFoundForMissingTripAndWritesNoAudit()
    {
        var audit = new CapturingAuditWriter();
        var service = NewService(
            OrganizationId.New(),
            new InMemoryTripHistoryRepository([]),
            new InMemoryTripRepository([]),
            new InMemoryTelemetryRecordRepository([]),
            audit: audit);

        var result = await service.RecalculateAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
    }

    [Fact]
    public async Task RecalculateAsync_ReturnsNotFoundForUnauthorizedVehicleGroupAndWritesNoAudit()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        var audit = new CapturingAuditWriter();
        var service = NewService(
            organizationId,
            new InMemoryTripHistoryRepository([trip]),
            new InMemoryTripRepository([]),
            new InMemoryTelemetryRecordRepository([]),
            [Guid.NewGuid()],
            audit);

        var result = await service.RecalculateAsync(trip.TripId);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
    }

    [Fact]
    public async Task RecalculateAsync_ReturnsValidationErrorWhenTripWindowHasNoTelemetry()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var start = NewTelemetry(organizationId, vehicleId, DateTimeOffset.UtcNow.AddMinutes(-30), 35.6892, 51.3890);
        var trip = new Trip(TripId.New(), start);
        var service = NewService(
            organizationId,
            new InMemoryTripHistoryRepository([NewTripRow(trip, Guid.NewGuid())]),
            new InMemoryTripRepository([trip]),
            new InMemoryTelemetryRecordRepository([]));

        var result = await service.RecalculateAsync(trip.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    private static TripRecalculationService NewService(
        OrganizationId organizationId,
        ITripHistoryRepository repository,
        ITripRepository tripRepository,
        ITelemetryRecordRepository telemetryRepository,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null,
        IAuditWriter? audit = null)
    {
        var history = new TripHistoryService(
            new TestOrganizationContext(organizationId, vehicleGroupIds),
            repository);

        return new TripRecalculationService(history, tripRepository, telemetryRepository, audit);
    }

    private static TripHistoryReadModel NewTripRow(
        Guid organizationId,
        Guid vehicleGroupId,
        string plateNumber = "TRIP-1")
    {
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var endedAt = startedAt.AddMinutes(20);

        return new TripHistoryReadModel(
            Guid.NewGuid(),
            organizationId,
            Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            Guid.NewGuid(),
            "Driver One",
            TripStatuses.Completed,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            startedAt,
            endedAt,
            endedAt,
            1200,
            3);
    }

    private static TripHistoryReadModel NewTripRow(
        Trip trip,
        Guid vehicleGroupId,
        string plateNumber = "TRIP-1") =>
        new(
            trip.Id.Value,
            trip.OrganizationId.Value,
            trip.VehicleId.Value,
            vehicleGroupId,
            plateNumber,
            trip.DriverId?.Value,
            trip.DriverId is null ? null : "Driver One",
            trip.Status,
            trip.StartTelemetryRecordId.Value,
            trip.EndTelemetryRecordId?.Value,
            trip.LastTelemetryRecordId.Value,
            trip.StartedAt,
            trip.EndedAt,
            trip.LastTelemetryAt,
            trip.DistanceMeters,
            trip.RoutePointCount);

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
            speedKph: 42,
            ignitionOn: true);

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

    private sealed class InMemoryTripHistoryRepository : ITripHistoryRepository
    {
        private readonly Func<IReadOnlyCollection<TripHistoryReadModel>> tripsFactory;

        public InMemoryTripHistoryRepository(IEnumerable<TripHistoryReadModel> trips)
            : this(() => trips.ToArray())
        {
        }

        public InMemoryTripHistoryRepository(Func<IReadOnlyCollection<TripHistoryReadModel>> tripsFactory)
        {
            this.tripsFactory = tripsFactory;
        }

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            var rows = tripsFactory()
                .Where(trip => trip.OrganizationId == query.OrganizationId)
                .Where(trip => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(trip.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TripHistoryReadModel>>(rows);
        }

        public Task<TripHistoryReadModel?> GetAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(tripsFactory().SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.TripId == tripId));
        }

        public Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TripRoutePointDto>>([]);
        }
    }

    private sealed class InMemoryTripRepository(IEnumerable<Trip> trips) : ITripRepository
    {
        private readonly List<Trip> trips = trips.ToList();

        public Task<Trip?> GetByIdAsync(
            OrganizationId organizationId,
            TripId tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.Id == tripId));
        }

        public Task<Trip?> GetActiveByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.VehicleId == vehicleId
                && trip.IsActive));
        }

        public Task AddAsync(Trip trip, CancellationToken cancellationToken)
        {
            trips.Add(trip);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryTelemetryRecordRepository(IEnumerable<TelemetryRecord> records)
        : ITelemetryRecordRepository
    {
        private readonly List<TelemetryRecord> records = records.ToList();

        public Task AddAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
        {
            records.Add(telemetryRecord);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByIdempotencyKeyAsync(
            OrganizationId organizationId,
            TrackingDeviceId trackingDeviceId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(records.Any(record =>
                record.OrganizationId == organizationId
                && record.TrackingDeviceId == trackingDeviceId
                && record.IdempotencyKey == idempotencyKey));
        }

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            var result = records
                .Where(record => record.OrganizationId == organizationId && record.VehicleId == vehicleId)
                .OrderByDescending(record => record.DeviceTimestamp)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(result);
        }

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleTimeRangeAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken)
        {
            var result = records
                .Where(record =>
                    record.OrganizationId == organizationId
                    && record.VehicleId == vehicleId
                    && record.DeviceTimestamp >= from
                    && record.DeviceTimestamp <= to)
                .OrderBy(record => record.DeviceTimestamp)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(result);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingAuditWriter : IAuditWriter
    {
        public List<CapturedAuditRecord> Records { get; } = [];

        public int SaveChangesCallCount { get; private set; }

        public Task RecordAsync(
            string action,
            string targetType,
            Guid targetId,
            IReadOnlyDictionary<string, object?> metadata,
            CancellationToken cancellationToken)
        {
            Records.Add(new CapturedAuditRecord(action, targetType, targetId, metadata));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed record CapturedAuditRecord(
        string Action,
        string TargetType,
        Guid TargetId,
        IReadOnlyDictionary<string, object?> Metadata);
}
