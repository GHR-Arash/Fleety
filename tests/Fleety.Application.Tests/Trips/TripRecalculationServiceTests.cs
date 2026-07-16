using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Trips;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;

namespace Fleety.Application.Tests.Trips;

public sealed class TripRecalculationServiceTests
{
    [Fact]
    public async Task RecalculateAsync_ReturnsCurrentTripDetail()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid(), plateNumber: "RECALC-1");
        var service = NewService(organizationId, new InMemoryTripHistoryRepository([trip]));

        var result = await service.RecalculateAsync(trip.TripId);

        Assert.True(result.IsSuccess);
        Assert.Equal(trip.TripId, result.Value.TripId);
        Assert.Equal("RECALC-1", result.Value.Trip.Vehicle.PlateNumber);
    }

    [Fact]
    public async Task RecalculateAsync_WritesAuditRecord()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = Guid.NewGuid();
        var trip = NewTripRow(organizationId.Value, vehicleGroupId);
        var audit = new CapturingAuditWriter();
        var service = NewService(organizationId, new InMemoryTripHistoryRepository([trip]), audit: audit);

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
            [Guid.NewGuid()],
            audit);

        var result = await service.RecalculateAsync(trip.TripId);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Empty(audit.Records);
        Assert.Equal(0, audit.SaveChangesCallCount);
    }

    private static TripRecalculationService NewService(
        OrganizationId organizationId,
        ITripHistoryRepository repository,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null,
        IAuditWriter? audit = null)
    {
        var history = new TripHistoryService(
            new TestOrganizationContext(organizationId, vehicleGroupIds),
            repository);

        return new TripRecalculationService(history, audit);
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

    private sealed class InMemoryTripHistoryRepository(IEnumerable<TripHistoryReadModel> trips)
        : ITripHistoryRepository
    {
        private readonly List<TripHistoryReadModel> trips = trips.ToList();

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            var rows = trips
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
            return Task.FromResult(trips.SingleOrDefault(trip =>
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
