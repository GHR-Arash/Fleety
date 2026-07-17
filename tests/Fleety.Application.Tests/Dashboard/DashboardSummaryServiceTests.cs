using Fleety.Application.Authorization;
using Fleety.Application.Dashboard;
using Fleety.Domain.Identity;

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
        var service = new DashboardSummaryService(
            new TestOrganizationContext(organizationId, UserId.New(), [allowedGroupId]),
            repository);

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
        var service = new DashboardSummaryService(
            new TestOrganizationContext(organizationId, UserId.New(), [allowedGroupId]),
            repository);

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
}
