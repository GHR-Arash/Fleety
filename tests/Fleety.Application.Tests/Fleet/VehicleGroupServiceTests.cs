using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class VehicleGroupServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesGroupForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryVehicleGroupRepository();
        var service = new VehicleGroupService(
            new TestOrganizationContext(organizationId),
            repository);

        var result = await service.CreateAsync(new(" Dispatch North ", " Morning shift "));

        Assert.True(result.IsSuccess);
        Assert.Equal(organizationId.Value, result.Value.OrganizationId);
        Assert.Equal("Dispatch North", result.Value.Name);
        Assert.Equal("Morning shift", result.Value.Description);
        Assert.Single(repository.Groups);
    }

    [Fact]
    public async Task CreateAsync_ReturnsConflictForDuplicateNameInOrganization()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryVehicleGroupRepository();
        repository.Groups.Add(new VehicleGroup(
            VehicleGroupId.New(),
            organizationId,
            "Dispatch North"));
        var service = new VehicleGroupService(
            new TestOrganizationContext(organizationId),
            repository);

        var result = await service.CreateAsync(new("dispatch north", null));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyCurrentOrganizationGroupsInNameOrder()
    {
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var repository = new InMemoryVehicleGroupRepository();
        repository.Groups.Add(new VehicleGroup(VehicleGroupId.New(), organizationId, "Zulu"));
        repository.Groups.Add(new VehicleGroup(VehicleGroupId.New(), otherOrganizationId, "Alpha"));
        repository.Groups.Add(new VehicleGroup(VehicleGroupId.New(), organizationId, "Alpha"));
        var service = new VehicleGroupService(
            new TestOrganizationContext(organizationId),
            repository);

        var groups = await service.ListAsync();

        Assert.Collection(
            groups,
            group => Assert.Equal("Alpha", group.Name),
            group => Assert.Equal("Zulu", group.Name));
        Assert.All(groups, group => Assert.Equal(organizationId.Value, group.OrganizationId));
    }

    [Fact]
    public async Task UpdateAsync_RejectsCrossOrganizationGroup()
    {
        var organizationId = OrganizationId.New();
        var otherOrganizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(
            VehicleGroupId.New(),
            otherOrganizationId,
            "Other");
        var repository = new InMemoryVehicleGroupRepository();
        repository.Groups.Add(vehicleGroup);
        var service = new VehicleGroupService(
            new TestOrganizationContext(organizationId),
            repository);

        var result = await service.UpdateAsync(new(vehicleGroup.Id.Value, "Updated", null));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryVehicleGroupRepository : IVehicleGroupRepository
    {
        public List<VehicleGroup> Groups { get; } = [];

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            Groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken)
        {
            var exists = Groups.Any(group =>
                group.OrganizationId == organizationId
                && !string.Equals(group.Id.Value.ToString(), excludedVehicleGroupId?.Value.ToString(), StringComparison.Ordinal)
                && string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(exists);
        }

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));
        }

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                Groups.Where(group => group.OrganizationId == organizationId).ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
