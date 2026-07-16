using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class DeviceAssignmentServiceTests
{
    [Fact]
    public async Task AssignAsync_CreatesActiveAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        var assignmentRepository = new InMemoryDeviceAssignmentRepository();
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryTrackingDeviceRepository([device]),
            assignmentRepository);

        var result = await service.AssignAsync(vehicle.Id.Value, new(device.Id.Value));

        Assert.True(result.IsSuccess);
        Assert.Equal(vehicle.Id.Value, result.Value.VehicleId);
        Assert.Equal(device.Id.Value, result.Value.TrackingDeviceId);
        Assert.Null(result.Value.EndedAt);
        Assert.Single(assignmentRepository.Assignments);
    }

    [Fact]
    public async Task AssignAsync_RejectsVehicleWithActiveDeviceAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        var otherDevice = NewDevice(organizationId);
        var assignmentRepository = new InMemoryDeviceAssignmentRepository([
            new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicle.Id, otherDevice.Id, DateTimeOffset.UtcNow)
        ]);
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryTrackingDeviceRepository([device, otherDevice]),
            assignmentRepository);

        var result = await service.AssignAsync(vehicle.Id.Value, new(device.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task AssignAsync_RejectsDeviceWithActiveVehicleAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var otherVehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        var assignmentRepository = new InMemoryDeviceAssignmentRepository([
            new DeviceAssignment(DeviceAssignmentId.New(), organizationId, otherVehicle.Id, device.Id, DateTimeOffset.UtcNow)
        ]);
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle, otherVehicle]),
            new InMemoryTrackingDeviceRepository([device]),
            assignmentRepository);

        var result = await service.AssignAsync(vehicle.Id.Value, new(device.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task AssignAsync_RejectsInactiveDevice()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        device.Deactivate();
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDeviceAssignmentRepository());

        var result = await service.AssignAsync(vehicle.Id.Value, new(device.Id.Value));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    [Fact]
    public async Task EndActiveForVehicleAsync_ClosesAssignment()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var assignment = new DeviceAssignment(
            DeviceAssignmentId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            DateTimeOffset.UtcNow.AddMinutes(-5));
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDeviceAssignmentRepository([assignment]));

        var result = await service.EndActiveForVehicleAsync(vehicleId.Value);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value.EndedAt);
        Assert.False(assignment.IsActive);
    }

    [Fact]
    public async Task ListByVehicleAsync_ReturnsNewestFirst()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var older = new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicle.Id, TrackingDeviceId.New(), DateTimeOffset.UtcNow.AddDays(-1));
        var newer = new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicle.Id, TrackingDeviceId.New(), DateTimeOffset.UtcNow);
        var service = new DeviceAssignmentService(
            new TestOrganizationContext(organizationId),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDeviceAssignmentRepository([older, newer]));

        var result = await service.ListByVehicleAsync(vehicle.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value,
            assignment => Assert.Equal(newer.Id.Value, assignment.Id),
            assignment => Assert.Equal(older.Id.Value, assignment.Id));
    }

    private static Vehicle NewVehicle(OrganizationId organizationId) =>
        new(VehicleId.New(), organizationId, VehicleGroupId.New(), Guid.NewGuid().ToString("N"));

    private static TrackingDevice NewDevice(OrganizationId organizationId) =>
        new(TrackingDeviceId.New(), organizationId, Guid.NewGuid().ToString("N"), "HttpJson", "hash");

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

    private sealed class InMemoryTrackingDeviceRepository(IEnumerable<TrackingDevice>? devices = null)
        : ITrackingDeviceRepository
    {
        private readonly List<TrackingDevice> devices = devices?.ToList() ?? [];

        public Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
        {
            devices.Add(device);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActiveExternalDeviceIdAsync(OrganizationId organizationId, string externalDeviceId, TrackingDeviceId? excludedDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<TrackingDevice?> GetByIdAsync(OrganizationId organizationId, TrackingDeviceId deviceId, CancellationToken cancellationToken) =>
            Task.FromResult(devices.SingleOrDefault(device => device.OrganizationId == organizationId && device.Id == deviceId));

        public Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
            string externalDeviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                devices.Where(device => string.Equals(
                    device.ExternalDeviceId,
                    externalDeviceId,
                    StringComparison.OrdinalIgnoreCase)).ToArray());

        public Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(devices.Where(device => device.OrganizationId == organizationId && !device.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDeviceAssignmentRepository(IEnumerable<DeviceAssignment>? assignments = null)
        : IDeviceAssignmentRepository
    {
        public List<DeviceAssignment> Assignments { get; } = assignments?.ToList() ?? [];

        public Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DeviceAssignment?> GetByIdAsync(OrganizationId organizationId, DeviceAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.Id == assignmentId));

        public Task<DeviceAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId && assignment.IsActive));

        public Task<DeviceAssignment?> GetActiveByDeviceAsync(OrganizationId organizationId, TrackingDeviceId trackingDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.TrackingDeviceId == trackingDeviceId && assignment.IsActive));

        public Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DeviceAssignment>>(Assignments.Where(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
