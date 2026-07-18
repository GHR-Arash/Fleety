using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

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
            new InMemoryVehicleGroupRepository([group]),
            new InMemoryMaintenanceRecordRepository([]));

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
            new InMemoryVehicleGroupRepository([group]),
            new InMemoryMaintenanceRecordRepository([]));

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
            new InMemoryVehicleGroupRepository([group]),
            new InMemoryMaintenanceRecordRepository([]));

        var vehicles = await service.ListActiveAsync();

        var vehicle = Assert.Single(vehicles);
        Assert.Equal("ACTIVE", vehicle.PlateNumber);
    }

    [Fact]
    public async Task ListActiveAsync_MarksVehiclesWithDueScheduledMaintenanceUnavailable()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var unavailableVehicle = new Vehicle(VehicleId.New(), organizationId, group.Id, "SERVICE");
        var availableVehicle = new Vehicle(VehicleId.New(), organizationId, group.Id, "READY");
        var plan = new MaintenancePlan(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            null,
            180,
            null,
            null,
            [group.Id]);
        var dueRecord = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            plan.Id,
            unavailableVehicle.Id,
            group.Id,
            DateTimeOffset.UtcNow.AddMinutes(-15),
            null);
        var repository = new InMemoryVehicleRepository();
        repository.Vehicles.AddRange([unavailableVehicle, availableVehicle]);
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]),
            new InMemoryMaintenanceRecordRepository([dueRecord]));

        var vehicles = await service.ListActiveAsync();

        Assert.True(vehicles.Single(vehicle => vehicle.PlateNumber == "SERVICE").IsUnderMaintenance);
        Assert.NotNull(vehicles.Single(vehicle => vehicle.PlateNumber == "SERVICE").NextMaintenanceScheduledAt);
        Assert.False(vehicles.Single(vehicle => vehicle.PlateNumber == "READY").IsUnderMaintenance);
    }

    [Fact]
    public async Task ListActiveAsync_DoesNotExposeMaintenanceAvailabilityForRestrictedGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Allowed");
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        var blockedVehicle = new Vehicle(VehicleId.New(), organizationId, blockedGroup.Id, "BLOCKED");
        var plan = new MaintenancePlan(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            null,
            180,
            null,
            null,
            [blockedGroup.Id]);
        var dueRecord = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            plan.Id,
            blockedVehicle.Id,
            blockedGroup.Id,
            DateTimeOffset.UtcNow.AddMinutes(-15),
            null);
        var repository = new InMemoryVehicleRepository();
        repository.Vehicles.Add(blockedVehicle);
        var service = new VehicleService(
            new TestOrganizationContext(organizationId, [allowedGroup.Id.Value]),
            repository,
            new InMemoryVehicleGroupRepository([allowedGroup, blockedGroup]),
            new InMemoryMaintenanceRecordRepository([dueRecord]));

        var vehicle = Assert.Single(await service.ListActiveAsync());

        Assert.False(vehicle.IsUnderMaintenance);
        Assert.Null(vehicle.NextMaintenanceScheduledAt);
    }

    [Fact]
    public async Task CreateAsync_RejectsCrossOrganizationVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), "Other");
        var service = new VehicleService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]),
            new InMemoryMaintenanceRecordRepository([]));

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

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds ?? [];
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

    private sealed class InMemoryMaintenanceRecordRepository(IEnumerable<MaintenanceRecord> records)
        : IMaintenanceRecordRepository
    {
        private readonly List<MaintenanceRecord> records = records.ToList();

        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(records.SingleOrDefault(record =>
                record.OrganizationId == organizationId && record.Id == maintenanceRecordId));

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>(
                records.Where(record => record.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
