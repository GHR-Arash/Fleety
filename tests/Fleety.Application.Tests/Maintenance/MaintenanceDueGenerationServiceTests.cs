using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Tests.Maintenance;

public sealed class MaintenanceDueGenerationServiceTests
{
    [Fact]
    public async Task GenerateDueAsync_CreatesRecordWhenDateMarkerIsDue()
    {
        var evaluatedAt = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, groupId, intervalDays: 1);
        plan.AdvanceAfterCompletion(evaluatedAt.AddDays(-2), null, null);
        var vehicle = NewVehicle(organizationId, groupId);
        var records = new InMemoryMaintenanceRecordRepository();
        var service = NewService(organizationId, records, new([plan]), new([vehicle]));

        var result = await service.GenerateDueAsync(evaluatedAt);

        Assert.Equal(1, result.CreatedCount);
        var record = Assert.Single(records.MaintenanceRecords);
        Assert.Equal(plan.Id, record.MaintenancePlanId);
        Assert.Equal(vehicle.Id, record.VehicleId);
        Assert.Equal(evaluatedAt.AddDays(-1), record.ScheduledAt);
        Assert.Equal(1, records.SaveChangesCallCount);
    }

    [Fact]
    public async Task GenerateDueAsync_CreatesRecordWhenOdometerMarkerIsReached()
    {
        var evaluatedAt = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, groupId, intervalOdometerMeters: 1000);
        plan.AdvanceAfterCompletion(evaluatedAt, 2_000, null);
        var vehicle = NewVehicle(organizationId, groupId, odometer: 3_050);
        var records = new InMemoryMaintenanceRecordRepository();
        var service = NewService(organizationId, records, new([plan]), new([vehicle]));

        var result = await service.GenerateDueAsync(evaluatedAt);

        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(evaluatedAt, Assert.Single(records.MaintenanceRecords).ScheduledAt);
    }

    [Fact]
    public async Task GenerateDueAsync_CreatesRecordWhenEngineHourMarkerIsReached()
    {
        var evaluatedAt = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, groupId, intervalEngineHours: 50);
        plan.AdvanceAfterCompletion(evaluatedAt, null, 100);
        var vehicle = NewVehicle(organizationId, groupId, engineHours: 151);
        var records = new InMemoryMaintenanceRecordRepository();
        var service = NewService(organizationId, records, new([plan]), new([vehicle]));

        var result = await service.GenerateDueAsync(evaluatedAt);

        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(vehicle.Id, Assert.Single(records.MaintenanceRecords).VehicleId);
    }

    [Fact]
    public async Task GenerateDueAsync_DoesNotDuplicateScheduledRecordForSamePlanAndVehicle()
    {
        var evaluatedAt = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, groupId, intervalDays: 1);
        var vehicle = NewVehicle(organizationId, groupId);
        plan.AdvanceAfterCompletion(evaluatedAt.AddDays(-2), null, null);
        var existing = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            plan.Id,
            vehicle.Id,
            groupId,
            evaluatedAt.AddDays(-1),
            null);
        var records = new InMemoryMaintenanceRecordRepository([existing]);
        var service = NewService(organizationId, records, new([plan]), new([vehicle]));

        var result = await service.GenerateDueAsync(evaluatedAt);

        Assert.Equal(0, result.CreatedCount);
        Assert.Single(records.MaintenanceRecords);
        Assert.Equal(0, records.SaveChangesCallCount);
    }

    [Fact]
    public async Task GenerateDueAsync_OnlyCreatesRecordsForAllowedVehicleGroups()
    {
        var evaluatedAt = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var organizationId = OrganizationId.New();
        var allowedGroupId = VehicleGroupId.New();
        var blockedGroupId = VehicleGroupId.New();
        var allowedPlan = NewPlan(organizationId, allowedGroupId, intervalDays: 1);
        var blockedPlan = NewPlan(organizationId, blockedGroupId, intervalDays: 1);
        allowedPlan.AdvanceAfterCompletion(evaluatedAt.AddDays(-2), null, null);
        blockedPlan.AdvanceAfterCompletion(evaluatedAt.AddDays(-2), null, null);
        var allowedVehicle = NewVehicle(organizationId, allowedGroupId);
        var blockedVehicle = NewVehicle(organizationId, blockedGroupId);
        var records = new InMemoryMaintenanceRecordRepository();
        var service = NewService(
            organizationId,
            records,
            new([allowedPlan, blockedPlan]),
            new([allowedVehicle, blockedVehicle]),
            [allowedGroupId.Value]);

        var result = await service.GenerateDueAsync(evaluatedAt);

        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(allowedVehicle.Id, Assert.Single(records.MaintenanceRecords).VehicleId);
    }

    private static MaintenanceDueGenerationService NewService(
        OrganizationId organizationId,
        InMemoryMaintenanceRecordRepository records,
        InMemoryMaintenancePlanRepository plans,
        InMemoryVehicleRepository vehicles,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null) =>
        new(new TestOrganizationContext(organizationId, vehicleGroupIds), plans, records, vehicles);

    private static MaintenancePlan NewPlan(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        int? intervalDays = null,
        decimal? intervalOdometerMeters = null,
        decimal? intervalEngineHours = null) =>
        new(
            MaintenancePlanId.New(),
            organizationId,
            $"Plan-{Guid.NewGuid():N}",
            null,
            intervalDays,
            intervalOdometerMeters,
            intervalEngineHours,
            [vehicleGroupId]);

    private static Vehicle NewVehicle(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        decimal? odometer = null,
        decimal? engineHours = null) =>
        new(
            VehicleId.New(),
            organizationId,
            vehicleGroupId,
            $"PLT-{Guid.NewGuid():N}",
            odometer: odometer,
            engineHours: engineHours);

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
