using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Tests.Maintenance;

public sealed class MaintenancePlanServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesPlanForAccessibleVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var repository = new InMemoryMaintenancePlanRepository();
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(NewCreateRequest([group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal("Oil service", result.Value.Name);
        Assert.Equal(180, result.Value.IntervalDays);
        Assert.Equal(10_000, result.Value.IntervalOdometerMeters);
        Assert.Equal(250, result.Value.IntervalEngineHours);
        Assert.Equal(group.Id.Value, Assert.Single(result.Value.VehicleGroupIds));
        Assert.Single(repository.MaintenancePlans);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAsync_ReturnsValidationWhenNoTriggerIsConfigured()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId),
            new InMemoryMaintenancePlanRepository(),
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreateAsync(new CreateMaintenancePlanRequest(
            "Incomplete",
            null,
            null,
            null,
            null,
            [group.Id.Value]));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    [Fact]
    public async Task CreateAsync_ReturnsNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = VehicleGroupId.New();
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId, [allowedGroup.Value]),
            new InMemoryMaintenancePlanRepository(),
            new InMemoryVehicleGroupRepository([blockedGroup]));

        var result = await service.CreateAsync(NewCreateRequest([blockedGroup.Id.Value]));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_NarrowsPlansByRestrictedVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = VehicleGroupId.New();
        var blockedGroup = VehicleGroupId.New();
        var allowed = NewPlan(organizationId, [allowedGroup], "Allowed");
        var blocked = NewPlan(organizationId, [blockedGroup], "Blocked");
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId, [allowedGroup.Value]),
            new InMemoryMaintenancePlanRepository([allowed, blocked]),
            new InMemoryVehicleGroupRepository([]));

        var results = await service.ListAsync();

        var result = Assert.Single(results);
        Assert.Equal(allowed.Id.Value, result.Id);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFoundWhenRestrictedUserCannotManageAllExistingGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Allowed");
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        var plan = NewPlan(organizationId, [allowedGroup.Id, blockedGroup.Id]);
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId, [allowedGroup.Id.Value]),
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleGroupRepository([allowedGroup]));

        var result = await service.UpdateAsync(new UpdateMaintenancePlanRequest(
            plan.Id.Value,
            "Restricted update",
            null,
            365,
            null,
            null,
            [allowedGroup.Id.Value]));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ChangeStatusAsync_ReturnsNotFoundWhenRestrictedUserCannotManageAllExistingGroups()
    {
        var organizationId = OrganizationId.New();
        var allowedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Allowed");
        var blockedGroup = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [allowedGroup.Id, blockedGroup]);
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId, [allowedGroup.Id.Value]),
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleGroupRepository([allowedGroup]));

        var result = await service.ChangeStatusAsync(
            new ChangeMaintenancePlanStatusRequest(plan.Id.Value, MaintenancePlanStatuses.Inactive));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesPlanDetails()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var plan = NewPlan(organizationId, [group.Id]);
        var repository = new InMemoryMaintenancePlanRepository([plan]);
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.UpdateAsync(new UpdateMaintenancePlanRequest(
            plan.Id.Value,
            "Annual inspection",
            "Safety inspection",
            365,
            null,
            null,
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal("Annual inspection", result.Value.Name);
        Assert.Equal(365, result.Value.IntervalDays);
        Assert.Null(result.Value.IntervalOdometerMeters);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task ChangeStatusAsync_ChangesPlanStatus()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var plan = NewPlan(organizationId, [group.Id]);
        var repository = new InMemoryMaintenancePlanRepository([plan]);
        var service = new MaintenancePlanService(
            new TestOrganizationContext(organizationId),
            repository,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.ChangeStatusAsync(
            new ChangeMaintenancePlanStatusRequest(plan.Id.Value, MaintenancePlanStatuses.Inactive));

        Assert.True(result.IsSuccess);
        Assert.Equal(MaintenancePlanStatuses.Inactive, result.Value.Status);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    private static CreateMaintenancePlanRequest NewCreateRequest(IReadOnlyCollection<Guid> vehicleGroupIds) =>
        new(
            "Oil service",
            "Engine oil and filters",
            180,
            10_000,
            250,
            vehicleGroupIds);

    private static MaintenancePlan NewPlan(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        string name = "Oil service") =>
        new(
            MaintenancePlanId.New(),
            organizationId,
            name,
            "Engine oil and filters",
            180,
            10_000,
            250,
            vehicleGroupIds);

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

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan>? maintenancePlans = null)
        : IMaintenancePlanRepository
    {
        public List<MaintenancePlan> MaintenancePlans { get; } = maintenancePlans?.ToList() ?? [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken)
        {
            MaintenancePlans.Add(maintenancePlan);
            return Task.CompletedTask;
        }

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(MaintenancePlans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(MaintenancePlans
                .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> vehicleGroups) : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> vehicleGroups = vehicleGroups.ToList();

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicleGroups.SingleOrDefault(group =>
                group.OrganizationId == organizationId && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(vehicleGroups
                .Where(group => group.OrganizationId == organizationId)
                .ToArray());

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludeVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
