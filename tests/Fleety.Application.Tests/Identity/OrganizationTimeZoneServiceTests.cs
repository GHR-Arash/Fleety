using Fleety.Application.Authorization;
using Fleety.Application.Identity;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Identity;

public sealed class OrganizationTimeZoneServiceTests
{
    [Fact]
    public async Task GetCurrentTimeZoneAsync_ReturnsConfiguredTimezone()
    {
        var organizationId = OrganizationId.New();
        var expected = TimeZoneInfo.Utc;
        var service = new OrganizationTimeZoneService(
            new TestOrganizationContext(organizationId),
            new InMemoryOrganizationSettingsRepository(organizationId.Value, expected.Id));

        var result = await service.GetCurrentTimeZoneAsync();

        Assert.Equal(expected.Id, result.Id);
    }

    [Fact]
    public async Task GetCurrentTimeZoneAsync_FallsBackToUtcForInvalidLegacyValue()
    {
        var organizationId = OrganizationId.New();
        var service = new OrganizationTimeZoneService(
            new TestOrganizationContext(organizationId),
            new InMemoryOrganizationSettingsRepository(organizationId.Value, "Not/AZone"));

        var result = await service.GetCurrentTimeZoneAsync();

        Assert.Equal(TimeZoneInfo.Utc.Id, result.Id);
    }

    [Fact]
    public void IsValidTimezone_RejectsUnknownTimezone()
    {
        Assert.False(OrganizationTimeZoneService.IsValidTimezone("Not/AZone"));
    }

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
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
