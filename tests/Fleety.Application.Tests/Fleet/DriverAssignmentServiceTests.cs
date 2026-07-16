using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class DriverAssignmentServiceTests
{
    [Fact]
    public async Task AssignAsync_CreatesActiveAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var assignmentRepository = new InMemoryDriverAssignmentRepository();
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            assignmentRepository);

        var result = await service.AssignAsync(new(vehicle.Id.Value, driver.Id.Value));

        Assert.True(result.IsSuccess);
        Assert.Equal(vehicle.Id.Value, result.Value.VehicleId);
        Assert.Equal(driver.Id.Value, result.Value.DriverId);
        Assert.Null(result.Value.EndedAt);
        Assert.Single(assignmentRepository.Assignments);
    }

    [Fact]
    public async Task AssignAsync_RejectsVehicleWithActiveDriverAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var otherDriver = new Driver(DriverId.New(), organizationId, "John Driver");
        var assignmentRepository = new InMemoryDriverAssignmentRepository([
            new DriverAssignment(DriverAssignmentId.New(), organizationId, vehicle.Id, otherDriver.Id, DateTimeOffset.UtcNow)
        ]);
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver, otherDriver]),
            assignmentRepository);

        var result = await service.AssignAsync(new(vehicle.Id.Value, driver.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task AssignAsync_RejectsDriverWithActiveVehicleAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var otherVehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var assignmentRepository = new InMemoryDriverAssignmentRepository([
            new DriverAssignment(DriverAssignmentId.New(), organizationId, otherVehicle.Id, driver.Id, DateTimeOffset.UtcNow)
        ]);
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle, otherVehicle]),
            new InMemoryDriverRepository([driver]),
            assignmentRepository);

        var result = await service.AssignAsync(new(vehicle.Id.Value, driver.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task AssignAsync_RejectsSuspendedDriver()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        driver.Suspend();
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryDriverAssignmentRepository());

        var result = await service.AssignAsync(new(vehicle.Id.Value, driver.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    [Fact]
    public async Task EndAsync_ClosesActiveAssignment()
    {
        var organizationId = OrganizationId.New();
        var assignment = new DriverAssignment(
            DriverAssignmentId.New(),
            organizationId,
            VehicleId.New(),
            DriverId.New(),
            DateTimeOffset.UtcNow.AddMinutes(-5));
        var repository = new InMemoryDriverAssignmentRepository([assignment]);
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository(),
            repository);

        var result = await service.EndAsync(assignment.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value.EndedAt);
        Assert.False(assignment.IsActive);
    }

    [Fact]
    public async Task ListByDriverAsync_ReturnsNewestFirst()
    {
        var organizationId = OrganizationId.New();
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var older = new DriverAssignment(DriverAssignmentId.New(), organizationId, VehicleId.New(), driver.Id, DateTimeOffset.UtcNow.AddDays(-1));
        var newer = new DriverAssignment(DriverAssignmentId.New(), organizationId, VehicleId.New(), driver.Id, DateTimeOffset.UtcNow);
        var service = new DriverAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository([driver]),
            new InMemoryDriverAssignmentRepository([older, newer]));

        var result = await service.ListByDriverAsync(driver.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value,
            assignment => Assert.Equal(newer.Id.Value, assignment.Id),
            assignment => Assert.Equal(older.Id.Value, assignment.Id));
    }

    private static Vehicle NewVehicle(OrganizationId organizationId) =>
        new(VehicleId.New(), organizationId, VehicleGroupId.New(), Guid.NewGuid().ToString("N"));

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle>? vehicles = null) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles?.ToList() ?? [];

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            vehicles.Add(vehicle);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActivePlateAsync(OrganizationId organizationId, string plateNumber, VehicleId? excludedVehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Vehicle?> GetByIdAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle => vehicle.OrganizationId == organizationId && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(vehicles.Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverRepository(IEnumerable<Driver>? drivers = null) : IDriverRepository
    {
        private readonly List<Driver> drivers = drivers?.ToList() ?? [];

        public Task AddAsync(Driver driver, CancellationToken cancellationToken)
        {
            drivers.Add(driver);
            return Task.CompletedTask;
        }

        public Task<Driver?> GetByIdAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult(drivers.SingleOrDefault(driver => driver.OrganizationId == organizationId && driver.Id == driverId));

        public Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Driver>>(drivers.Where(driver => driver.OrganizationId == organizationId && !driver.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverAssignmentRepository(IEnumerable<DriverAssignment>? assignments = null)
        : IDriverAssignmentRepository
    {
        public List<DriverAssignment> Assignments { get; } = assignments?.ToList() ?? [];

        public Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DriverAssignment?> GetByIdAsync(OrganizationId organizationId, DriverAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.Id == assignmentId));

        public Task<DriverAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId && assignment.IsActive));

        public Task<DriverAssignment?> GetActiveByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.DriverId == driverId && assignment.IsActive));

        public Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DriverAssignment>>(Assignments.Where(assignment => assignment.OrganizationId == organizationId && assignment.DriverId == driverId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
