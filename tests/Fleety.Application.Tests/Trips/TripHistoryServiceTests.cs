using Fleety.Application.Authorization;
using Fleety.Application.Trips;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;

namespace Fleety.Application.Tests.Trips;

public sealed class TripHistoryServiceTests
{
    [Fact]
    public async Task ListAsync_FiltersByCurrentVehicleGroupClaims()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryTripHistoryRepository([
            NewTripRow(organizationId.Value, allowedGroupId, plateNumber: "ALLOW"),
            NewTripRow(organizationId.Value, blockedGroupId, plateNumber: "BLOCK")
        ]);
        var service = new TripHistoryService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);

        var results = await service.ListAsync(new(null, null, null, null, null, null, null));

        var result = Assert.Single(results);
        Assert.Equal("ALLOW", result.Vehicle.PlateNumber);
    }

    [Fact]
    public async Task ListAsync_ReturnsEmptyForUnauthorizedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryTripHistoryRepository([
            NewTripRow(organizationId.Value, blockedGroupId, plateNumber: "BLOCK")
        ]);
        var service = new TripHistoryService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);

        var results = await service.ListAsync(new(null, null, blockedGroupId, null, null, null, null));

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetAsync_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        var service = new TripHistoryService(
            new TestOrganizationContext(organizationId, [Guid.NewGuid()]),
            new InMemoryTripHistoryRepository([trip]));

        var result = await service.GetAsync(trip.TripId);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_NormalizesLimit()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryTripHistoryRepository([]);
        var service = new TripHistoryService(new TestOrganizationContext(organizationId), repository);

        await service.ListAsync(new(null, null, null, null, null, null, 9999));

        Assert.Equal(500, repository.LastListQuery?.Limit);
    }

    [Fact]
    public async Task ListRouteAsync_ReturnsRouteAfterAuthorizingTrip()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        var routePointId = Guid.NewGuid();
        var repository = new InMemoryTripHistoryRepository(
            [trip],
            [
                new TripRoutePointDto(
                    routePointId,
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    35.6892,
                    51.3890,
                    42,
                    87,
                    1)
            ]);
        var service = new TripHistoryService(new TestOrganizationContext(organizationId), repository);

        var result = await service.ListRouteAsync(trip.TripId);

        Assert.True(result.IsSuccess);
        Assert.Equal(routePointId, Assert.Single(result.Value).RoutePointId);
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

    private sealed class InMemoryTripHistoryRepository(
        IEnumerable<TripHistoryReadModel> trips,
        IEnumerable<TripRoutePointDto>? route = null)
        : ITripHistoryRepository
    {
        private readonly List<TripHistoryReadModel> trips = trips.ToList();
        private readonly List<TripRoutePointDto> route = route?.ToList() ?? [];

        public TripHistoryListQuery? LastListQuery { get; private set; }

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            LastListQuery = query;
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
            return Task.FromResult<IReadOnlyCollection<TripRoutePointDto>>(route.ToArray());
        }
    }
}
