using Fleety.Application.Authorization;
using Fleety.Application.Dashboard;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Application.Tests.Dashboard;

public sealed class DashboardSummaryServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ReturnsNullForRestrictedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new CapturingDashboardSummaryRepository();
        var context = new TestOrganizationContext(organizationId, UserId.New(), [allowedGroupId]);
        var service = new DashboardSummaryService(
            context,
            repository,
            NewDueGenerationService(context));

        var result = await service.GetSummaryAsync(new(blockedGroupId, null, null));

        Assert.Null(result);
        Assert.Null(repository.LastQuery);
    }

    [Fact]
    public async Task GetSummaryAsync_PassesOrganizationPeriodAndVehicleGroupScope()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var from = new DateTimeOffset(2026, 7, 17, 8, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 7, 17, 18, 0, 0, TimeSpan.Zero);
        var repository = new CapturingDashboardSummaryRepository();
        var context = new TestOrganizationContext(organizationId, UserId.New(), [allowedGroupId]);
        var service = new DashboardSummaryService(
            context,
            repository,
            NewDueGenerationService(context));

        var result = await service.GetSummaryAsync(new(allowedGroupId, from, to));

        Assert.NotNull(result);
        Assert.NotNull(repository.LastQuery);
        Assert.Equal(organizationId.Value, repository.LastQuery.OrganizationId);
        Assert.Equal(allowedGroupId, repository.LastQuery.VehicleGroupId);
        Assert.Equal(from, repository.LastQuery.From);
        Assert.Equal(to, repository.LastQuery.To);
        Assert.Equal([allowedGroupId], repository.LastQuery.VehicleGroupIds);
    }

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<Guid> vehicleGroupIds) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = userId;

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds;
    }

    private static MaintenanceDueGenerationService NewDueGenerationService(TestOrganizationContext context) =>
        new(
            context,
            new EmptyMaintenancePlanRepository(),
            new EmptyMaintenanceRecordRepository(),
            new EmptyVehicleRepository());

    private sealed class CapturingDashboardSummaryRepository : IDashboardSummaryRepository
    {
        public DashboardSummaryQuery? LastQuery { get; private set; }

        public Task<DashboardSummaryDto> GetSummaryAsync(
            DashboardSummaryQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            return Task.FromResult(new DashboardSummaryDto(
                query.From ?? query.EvaluatedAt,
                query.To ?? query.EvaluatedAt,
                [],
                [],
                new DashboardTripSummaryDto(0, 0, 0, 0, "/trips"),
                new DashboardAlertSummaryDto(0, 0, 0, "/alerts"),
                new DashboardMaintenanceSummaryDto(0, 0, "/maintenance")));
        }
    }

    private sealed class EmptyMaintenancePlanRepository : IMaintenancePlanRepository
    {
        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult<MaintenancePlan?>(null);

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class EmptyMaintenanceRecordRepository : IMaintenanceRecordRepository
    {
        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult<MaintenanceRecord?>(null);

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class EmptyVehicleRepository : IVehicleRepository
    {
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
            Task.FromResult<Vehicle?>(null);

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
