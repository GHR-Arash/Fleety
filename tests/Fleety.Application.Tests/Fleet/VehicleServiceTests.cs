using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class VehicleServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesVehicleForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var vehicleRepository = new InMemoryVehicleRepository();
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            vehicleRepository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new(
            group.Id.Value,
            " ABC-123 ",
            "VIN1",
            "Ford",
            "Transit",
            2024,
            "Van",
            "Diesel",
            100,
            20,
            3));

        Assert.True(result.IsSuccess);
        Assert.Equal(organizationId.Value, result.Value.OrganizationId);
        Assert.Equal(group.Id.Value, result.Value.VehicleGroupId);
        Assert.Equal("ABC-123", result.Value.PlateNumber);
        Assert.Single(vehicleRepository.Vehicles);
    }

    [Fact]
    public async Task CreateAsync_ReturnsConflictForDuplicateActivePlate()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var vehicleRepository = new InMemoryVehicleRepository();
        vehicleRepository.Vehicles.Add(new Vehicle(
            VehicleId.New(),
            organizationId,
            group.Id,
            "ABC-123"));
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            vehicleRepository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new(
            group.Id.Value,
            "abc-123",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task ListActiveAsync_ExcludesArchivedAndOtherOrganizationVehicles()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var archived = new Vehicle(VehicleId.New(), organizationId, group.Id, "ARCHIVED");
        archived.Archive();
        var repository = new InMemoryVehicleRepository();
        repository.Vehicles.Add(new Vehicle(VehicleId.New(), organizationId, group.Id, "ACTIVE"));
        repository.Vehicles.Add(archived);
        repository.Vehicles.Add(new Vehicle(VehicleId.New(), OrganizationId.New(), group.Id, "OTHER"));
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var vehicles = await service.ListActiveAsync();

        var vehicle = Assert.Single(vehicles);
        Assert.Equal("ACTIVE", vehicle.PlateNumber);
    }

    [Fact]
    public async Task CreateAsync_RejectsCrossOrganizationVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), "Other");
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]));

        var result = await service.CreateAsync(new(
            otherGroup.Id.Value,
            "ABC-123",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryVehicleRepository : IVehicleRepository
    {
        public List<Vehicle> Vehicles { get; } = [];

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            Vehicles.Add(vehicle);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken)
        {
            var exists = Vehicles.Any(vehicle =>
                vehicle.OrganizationId == organizationId
                && !vehicle.IsArchived
                && vehicle.Id != excludedVehicleId
                && string.Equals(vehicle.PlateNumber, plateNumber, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(exists);
        }

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Id == vehicleId));
        }

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Vehicle>>(
                Vehicles
                    .Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> groups)
        : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> groups = groups.ToList();

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));
        }

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                groups.Where(group => group.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
