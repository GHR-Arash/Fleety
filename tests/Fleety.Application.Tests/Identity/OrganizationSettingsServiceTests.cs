using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Identity;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Identity;

public sealed class OrganizationSettingsServiceTests
{
    [Fact]
    public async Task UpdateAsync_RequiresOrganizationAdministrator()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryOrganizationSettingsRepository(organizationId.Value);
        var service = new OrganizationSettingsService(
            new TestOrganizationContext(organizationId, [FleetyRoles.Dispatcher]),
            repository);

        var result = await service.UpdateAsync(new("Fleet Ops", TimeZoneInfo.Utc.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error?.Code);
        Assert.False(repository.UpdateCalled);
    }

    [Fact]
    public async Task UpdateAsync_WritesOrganizationSettingsForAdministrators()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryOrganizationSettingsRepository(organizationId.Value);
        var auditWriter = new CapturingAuditWriter();
        var service = new OrganizationSettingsService(
            new TestOrganizationContext(organizationId, [FleetyRoles.OrganizationAdministrator]),
            repository,
            auditWriter);

        var result = await service.UpdateAsync(new("Fleet Ops", TimeZoneInfo.Utc.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal("Fleet Ops", result.Value.Name);
        Assert.True(repository.UpdateCalled);
        Assert.Equal(AuditActions.OrganizationUpdated, Assert.Single(auditWriter.Actions));
    }

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<string> roles) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = roles;

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryOrganizationSettingsRepository(Guid organizationId)
        : IOrganizationSettingsRepository
    {
        public bool UpdateCalled { get; private set; }

        public Task<OrganizationSettingsDto?> GetAsync(
            OrganizationId requestedOrganizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                requestedOrganizationId.Value == organizationId
                    ? new OrganizationSettingsDto(organizationId, "Existing", TimeZoneInfo.Utc.Id)
                    : null);

        public Task<OrganizationSettingsDto?> UpdateAsync(
            OrganizationId requestedOrganizationId,
            string name,
            string defaultTimezone,
            CancellationToken cancellationToken)
        {
            UpdateCalled = true;
            return Task.FromResult<OrganizationSettingsDto?>(
                requestedOrganizationId.Value == organizationId
                    ? new OrganizationSettingsDto(organizationId, name, defaultTimezone)
                    : null);
        }
    }

    private sealed class CapturingAuditWriter : IAuditWriter
    {
        public List<string> Actions { get; } = [];

        public Task RecordAsync(
            string action,
            string targetType,
            Guid targetId,
            IReadOnlyDictionary<string, object?> metadata,
            CancellationToken cancellationToken = default)
        {
            Actions.Add(action);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
