using Fleety.Application.Authorization;
using Fleety.Application.Identity;
using Fleety.Application.Reports;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Reports;

public sealed class VehicleActivityReportServiceTests
{
    [Fact]
    public async Task ListAsync_ReturnsAuthorizedRows()
    {
        var organizationId = OrganizationId.New();
        var groupId = Guid.NewGuid();
        var row = NewRow(groupId, "FLT-100");
        var repository = new InMemoryVehicleActivityReportRepository([row]);
        var context = new TestOrganizationContext(organizationId);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));

        var results = await service.ListAsync(new(groupId, null, null, null));

        var result = Assert.Single(results);
        Assert.Equal("FLT-100", result.PlateNumber);
        Assert.NotNull(repository.LastQuery);
        Assert.Equal(organizationId.Value, repository.LastQuery.OrganizationId);
        Assert.Equal(groupId, repository.LastQuery.VehicleGroupId);
        Assert.Equal(500, repository.LastQuery.Limit);
    }

    [Fact]
    public async Task ListAsync_ReturnsEmptyForUnauthorizedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([
            NewRow(blockedGroupId, "BLOCK")
        ]);
        var context = new TestOrganizationContext(organizationId, [allowedGroupId]);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));

        var results = await service.ListAsync(new(blockedGroupId, null, null, null));

        Assert.Empty(results);
        Assert.Null(repository.LastQuery);
    }

    [Fact]
    public async Task ListAsync_PassesVehicleGroupClaimsAndNormalizesLimit()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([]);
        var context = new TestOrganizationContext(organizationId, [allowedGroupId]);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));

        await service.ListAsync(new(null, null, null, 5000));

        Assert.Equal([allowedGroupId], repository.LastQuery?.VehicleGroupIds);
        Assert.Equal(1000, repository.LastQuery?.Limit);
    }

    [Fact]
    public async Task ExportCsvAsync_PassesNormalizedQueryToRepository()
    {
        var organizationId = OrganizationId.New();
        var requestedGroupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([]);
        var context = new TestOrganizationContext(organizationId);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));
        var from = DateTimeOffset.UtcNow.AddDays(-1);
        var to = DateTimeOffset.UtcNow;

        await service.ExportCsvAsync(new(requestedGroupId, from, to, 5000));

        Assert.NotNull(repository.LastQuery);
        Assert.Equal(organizationId.Value, repository.LastQuery.OrganizationId);
        Assert.Equal(requestedGroupId, repository.LastQuery.VehicleGroupId);
        Assert.Equal(from, repository.LastQuery.From);
        Assert.Equal(to, repository.LastQuery.To);
        Assert.Equal(1000, repository.LastQuery.Limit);
    }

    [Fact]
    public async Task ExportCsvAsync_ReturnsHeaderOnlyForUnauthorizedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([
            NewRow(blockedGroupId, "BLOCK")
        ]);
        var context = new TestOrganizationContext(organizationId, [allowedGroupId]);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));

        var result = await service.ExportCsvAsync(new(blockedGroupId, null, null, null));

        Assert.Null(repository.LastQuery);
        Assert.DoesNotContain("BLOCK", result.Content);
        Assert.Single(result.Content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task ExportCsvAsync_PassesVehicleGroupClaimsToRepository()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([]);
        var context = new TestOrganizationContext(organizationId, [allowedGroupId]);
        var service = new VehicleActivityReportService(
            context,
            repository,
            NewTimeZoneService(context));

        await service.ExportCsvAsync(new(null, null, null, null));

        Assert.Equal([allowedGroupId], repository.LastQuery?.VehicleGroupIds);
        Assert.Equal(500, repository.LastQuery?.Limit);
    }

    private static VehicleActivityReportRow NewRow(Guid vehicleGroupId, string plateNumber)
    {
        return new VehicleActivityReportRow(
            Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            null,
            null,
            "Unknown",
            null,
            null,
            0,
            0,
            0,
            0,
            0,
            0);
    }

    private static OrganizationTimeZoneService NewTimeZoneService(TestOrganizationContext context) =>
        new(context, new InMemoryOrganizationSettingsRepository(context.OrganizationId.Value, TimeZoneInfo.Utc.Id));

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

    private sealed class InMemoryVehicleActivityReportRepository(
        IEnumerable<VehicleActivityReportRow> rows)
        : IVehicleActivityReportRepository
    {
        private readonly List<VehicleActivityReportRow> rows = rows.ToList();

        public VehicleActivityReportQuery? LastQuery { get; private set; }

        public Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
            VehicleActivityReportQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            var results = rows
                .Where(row => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(row.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<VehicleActivityReportRow>>(results);
        }
    }

    private sealed class InMemoryOrganizationSettingsRepository(Guid organizationId, string timezone)
        : IOrganizationSettingsRepository
    {
        public Task<OrganizationSettingsDto?> GetAsync(
            OrganizationId requestedOrganizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                requestedOrganizationId.Value == organizationId
                    ? new OrganizationSettingsDto(organizationId, "Test", timezone)
                    : null);

        public Task<OrganizationSettingsDto?> UpdateAsync(
            OrganizationId requestedOrganizationId,
            string name,
            string defaultTimezone,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(requestedOrganizationId.Value, name, defaultTimezone));
    }
}
