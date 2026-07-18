using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Tests.Maintenance;

public sealed class MaintenanceRecordServiceTests
{
    [Fact]
    public async Task CreateAsync_SchedulesRecordForAssignedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [groupId]);
        var vehicle = NewVehicle(organizationId, groupId);
        var records = new InMemoryMaintenanceRecordRepository();
        var service = NewService(organizationId, records, new([plan]), new([vehicle]));

        var result = await service.CreateAsync(new(
            plan.Id.Value,
            vehicle.Id.Value,
            DateTimeOffset.UtcNow.AddDays(7),
            "Schedule service"));

        Assert.True(result.IsSuccess);
        Assert.Equal(vehicle.Id.Value, result.Value.VehicleId);
        Assert.Equal(groupId.Value, result.Value.VehicleGroupId);
        Assert.Single(records.MaintenanceRecords);
        Assert.Equal(1, records.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAsync_ReturnsValidationWhenPlanDoesNotCoverVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var plan = NewPlan(organizationId, [VehicleGroupId.New()]);
        var vehicle = NewVehicle(organizationId, VehicleGroupId.New());
        var service = NewService(
            organizationId,
            new InMemoryMaintenanceRecordRepository(),
            new([plan]),
            new([vehicle]));

        var result = await service.CreateAsync(new(
            plan.Id.Value,
            vehicle.Id.Value,
            DateTimeOffset.UtcNow,
            null));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_NarrowsRecordsByRestrictedVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = VehicleGroupId.New();
        var blockedGroup = VehicleGroupId.New();
        var allowed = NewRecord(organizationId, allowedGroup);
        var blocked = NewRecord(organizationId, blockedGroup);
        var service = NewService(
            organizationId,
            new InMemoryMaintenanceRecordRepository([allowed, blocked]),
            new([]),
            new([]),
            [allowedGroup.Value]);

        var results = await service.ListAsync();

        var result = Assert.Single(results);
        Assert.Equal(allowed.Id.Value, result.Id);
    }

    [Fact]
    public async Task CompleteAsync_CompletesRecordAndAdvancesPlan()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [groupId]);
        var record = NewRecord(organizationId, groupId, plan.Id);
        var records = new InMemoryMaintenanceRecordRepository([record]);
        var service = NewService(organizationId, records, new([plan]), new([]));
        var completedAt = DateTimeOffset.UtcNow;

        var result = await service.CompleteAsync(new(
            record.Id.Value,
            completedAt,
            125_000,
            450,
            800,
            "Done"));

        Assert.True(result.IsSuccess);
        Assert.Equal(MaintenanceRecordStatuses.Completed, result.Value.Status);
        Assert.Equal(completedAt.AddDays(180), plan.NextDueAt);
        Assert.Equal(135_000, plan.NextDueOdometerMeters);
        Assert.Equal(700, plan.NextDueEngineHours);
        Assert.Equal(1, records.SaveChangesCallCount);
    }

    [Fact]
    public async Task CompleteAsync_ReturnsConflictForAlreadyCompletedRecord()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [groupId]);
        var record = NewRecord(organizationId, groupId, plan.Id);
        record.Complete(DateTimeOffset.UtcNow, null, null, null, null);
        var service = NewService(
            organizationId,
            new InMemoryMaintenanceRecordRepository([record]),
            new([plan]),
            new([]));

        var result = await service.CompleteAsync(new(
            record.Id.Value,
            DateTimeOffset.UtcNow,
            null,
            null,
            null,
            null));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    private static MaintenanceRecordService NewService(
        OrganizationId organizationId,
        InMemoryMaintenanceRecordRepository records,
        InMemoryMaintenancePlanRepository plans,
        InMemoryVehicleRepository vehicles,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
    {
        var context = new TestOrganizationContext(organizationId, vehicleGroupIds);
        return new(
            context,
            records,
            plans,
            vehicles,
            new MaintenanceDueGenerationService(context, plans, records, vehicles));
    }

    private static MaintenancePlan NewPlan(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds) =>
        new(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            "Engine oil and filters",
            180,
            10_000,
            250,
            vehicleGroupIds);

    private static Vehicle NewVehicle(OrganizationId organizationId, VehicleGroupId vehicleGroupId) =>
        new(
            VehicleId.New(),
            organizationId,
            vehicleGroupId,
            $"PLT-{Guid.NewGuid():N}");

    private static MaintenanceRecord NewRecord(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        MaintenancePlanId? maintenancePlanId = null) =>
        new(
            MaintenanceRecordId.New(),
            organizationId,
            maintenancePlanId ?? MaintenancePlanId.New(),
            VehicleId.New(),
            vehicleGroupId,
            DateTimeOffset.UtcNow,
            null);

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.MaintenanceManager];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds ?? [];
    }

    private sealed class InMemoryMaintenanceRecordRepository(IEnumerable<MaintenanceRecord>? records = null)
        : IMaintenanceRecordRepository
    {
        public List<MaintenanceRecord> MaintenanceRecords { get; } = records?.ToList() ?? [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken)
        {
            MaintenanceRecords.Add(maintenanceRecord);
            return Task.CompletedTask;
        }

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(MaintenanceRecords.SingleOrDefault(record =>
                record.OrganizationId == organizationId && record.Id == maintenanceRecordId));

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>(MaintenanceRecords
                .Where(record => record.OrganizationId == organizationId)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan> plans)
        : IMaintenancePlanRepository
    {
        private readonly List<MaintenancePlan> plans = plans.ToList();

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(plans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(plans
                .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle> vehicles) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles.ToList();

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(vehicles
                .Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
