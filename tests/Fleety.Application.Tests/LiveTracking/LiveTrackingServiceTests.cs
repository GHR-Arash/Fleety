using Fleety.Application.Authorization;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.Tests.LiveTracking;

public sealed class LiveTrackingServiceTests
{
    [Fact]
    public async Task ListVehiclesAsync_ReturnsUnknownForVehicleWithoutLatestState()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryLiveTrackingRepository([
            NewVehicleRow(organizationId.Value, VehicleGroupId: Guid.NewGuid(), LatestStatus: null)
        ]);
        var service = new LiveTrackingService(new TestOrganizationContext(organizationId), repository);

        var results = await service.ListVehiclesAsync(new(null, null, null, null));

        var result = Assert.Single(results);
        Assert.Equal(LatestVehicleStateStatuses.Unknown, result.Status);
        Assert.Null(result.Latitude);
    }

    [Fact]
    public async Task ListVehiclesAsync_FiltersByCurrentVehicleGroupClaims()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryLiveTrackingRepository([
            NewVehicleRow(organizationId.Value, allowedGroupId, PlateNumber: "ALLOW"),
            NewVehicleRow(organizationId.Value, blockedGroupId, PlateNumber: "BLOCK")
        ]);
        var service = new LiveTrackingService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);

        var results = await service.ListVehiclesAsync(new(null, null, null, null));

        var result = Assert.Single(results);
        Assert.Equal("ALLOW", result.PlateNumber);
    }

    [Fact]
    public async Task GetVehicleAsync_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = Guid.NewGuid();
        var repository = new InMemoryLiveTrackingRepository([
            NewVehicleRow(organizationId.Value, Guid.NewGuid(), VehicleId: vehicleId)
        ]);
        var service = new LiveTrackingService(
            new TestOrganizationContext(organizationId, [Guid.NewGuid()]),
            repository);

        var result = await service.GetVehicleAsync(vehicleId);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ListTrailAsync_NormalizesLimit()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var repository = new InMemoryLiveTrackingRepository([
            NewVehicleRow(organizationId.Value, groupId, VehicleId: vehicleId)
        ]);
        var service = new LiveTrackingService(new TestOrganizationContext(organizationId), repository);

        var result = await service.ListTrailAsync(vehicleId, new(9999, null));

        Assert.True(result.IsSuccess);
        Assert.Equal(500, repository.LastTrailQuery?.Limit);
    }

    [Fact]
    public async Task GetVehicleAsync_MapsMaintenanceAvailability()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = Guid.NewGuid();
        var scheduledAt = DateTimeOffset.UtcNow.AddHours(-1);
        var repository = new InMemoryLiveTrackingRepository([
            NewVehicleRow(
                organizationId.Value,
                Guid.NewGuid(),
                VehicleId: vehicleId,
                IsUnderMaintenance: true,
                NextMaintenanceScheduledAt: scheduledAt)
        ]);
        var service = new LiveTrackingService(new TestOrganizationContext(organizationId), repository);

        var result = await service.GetVehicleAsync(vehicleId);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsUnderMaintenance);
        Assert.Equal(scheduledAt, result.Value.NextMaintenanceScheduledAt);
    }

    private static LiveVehicleReadModel NewVehicleRow(
        Guid OrganizationId,
        Guid VehicleGroupId,
        Guid? VehicleId = null,
        string PlateNumber = "ABC-123",
        string? LatestStatus = LatestVehicleStateStatuses.Moving,
        bool IsUnderMaintenance = false,
        DateTimeOffset? NextMaintenanceScheduledAt = null)
    {
        return new LiveVehicleReadModel(
            VehicleId ?? Guid.NewGuid(),
            OrganizationId,
            VehicleGroupId,
            PlateNumber,
            Vin: null,
            Manufacturer: "Fleety",
            Model: "Verifier",
            ProductionYear: 2026,
            Type: "Van",
            FuelType: "Gasoline",
            Odometer: 100,
            EngineHours: 10,
            Capacity: 2,
            LatestStatus,
            Latitude: LatestStatus is null ? null : 35.6892,
            Longitude: LatestStatus is null ? null : 51.3890,
            SpeedKph: 42,
            HeadingDegrees: 87,
            IgnitionOn: true,
            DeviceTimestamp: DateTimeOffset.UtcNow,
            ReceivedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            IsStale: false,
            DriverId: Guid.NewGuid(),
            DriverDisplayName: "Driver One",
            DeviceId: Guid.NewGuid(),
            DeviceExternalDeviceId: "tracker-001",
            DeviceProtocol: "HttpJson",
            IsUnderMaintenance: IsUnderMaintenance,
            NextMaintenanceScheduledAt: NextMaintenanceScheduledAt);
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

    private sealed class InMemoryLiveTrackingRepository(IEnumerable<LiveVehicleReadModel> vehicles)
        : ILiveTrackingRepository
    {
        private readonly List<LiveVehicleReadModel> vehicles = vehicles.ToList();

        public LiveVehicleTrailQuery? LastTrailQuery { get; private set; }

        public Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(
            LiveVehicleQuery query,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<LiveVehicleReadModel>>(
                vehicles.Where(vehicle => vehicle.OrganizationId == query.OrganizationId).ToArray());
        }

        public Task<LiveVehicleReadModel?> GetVehicleAsync(
            Guid organizationId,
            Guid vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.VehicleId == vehicleId));
        }

        public Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(
            LiveVehicleTrailQuery query,
            CancellationToken cancellationToken)
        {
            LastTrailQuery = query;
            return Task.FromResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>([]);
        }
    }
}
