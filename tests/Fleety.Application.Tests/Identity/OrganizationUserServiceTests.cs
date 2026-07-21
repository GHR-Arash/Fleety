using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Identity;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Identity;

public sealed class OrganizationUserServiceTests
{
    [Fact]
    public async Task ListAsync_RequiresOrganizationAdministrator()
    {
        var organizationId = OrganizationId.New();
        var service = new OrganizationUserService(
            new TestOrganizationContext(organizationId, UserId.New(), [FleetyRoles.Dispatcher]),
            new InMemoryOrganizationUserRepository(),
            new InMemoryVehicleGroupRepository());

        var result = await service.ListAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error?.Code);
    }

    [Fact]
    public async Task ChangeStatusAsync_PreventsDeactivatingLastActiveSelfAdministrator()
    {
        var organizationId = OrganizationId.New();
        var adminId = UserId.New();
        var repository = new InMemoryOrganizationUserRepository();
        repository.Users.Add(UserDto(organizationId, adminId, [FleetyRoles.OrganizationAdministrator]));
        var service = new OrganizationUserService(
            new TestOrganizationContext(organizationId, adminId, [FleetyRoles.OrganizationAdministrator]),
            repository,
            new InMemoryVehicleGroupRepository());

        var result = await service.ChangeStatusAsync(new(adminId.Value, IsActive: false));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task ChangeRolesAsync_ClearsVehicleGroupClaimsWhenUserBecomesAdministrator()
    {
        var organizationId = OrganizationId.New();
        var adminId = UserId.New();
        var targetId = UserId.New();
        var restrictedGroupId = Guid.NewGuid();
        var repository = new InMemoryOrganizationUserRepository();
        repository.Users.Add(UserDto(organizationId, adminId, [FleetyRoles.OrganizationAdministrator]));
        repository.Users.Add(UserDto(organizationId, targetId, [FleetyRoles.Dispatcher], [restrictedGroupId]));
        var service = new OrganizationUserService(
            new TestOrganizationContext(organizationId, adminId, [FleetyRoles.OrganizationAdministrator]),
            repository,
            new InMemoryVehicleGroupRepository());

        var result = await service.ChangeRolesAsync(new(targetId.Value, [FleetyRoles.OrganizationAdministrator]));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.VehicleGroupIds);
        Assert.Empty(repository.LastReplacedVehicleGroupIds);
    }

    [Fact]
    public async Task ChangeRolesAsync_RequiresOrganizationAdministrator()
    {
        var organizationId = OrganizationId.New();
        var dispatcherId = UserId.New();
        var targetId = UserId.New();
        var repository = new InMemoryOrganizationUserRepository();
        repository.Users.Add(UserDto(organizationId, targetId, [FleetyRoles.Dispatcher]));
        var service = new OrganizationUserService(
            new TestOrganizationContext(organizationId, dispatcherId, [FleetyRoles.Dispatcher]),
            repository,
            new InMemoryVehicleGroupRepository());

        var result = await service.ChangeRolesAsync(new(targetId.Value, [FleetyRoles.FleetManager]));

        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error?.Code);
    }

    [Fact]
    public async Task ChangePasswordAsync_RejectsMismatchedConfirmation()
    {
        var organizationId = OrganizationId.New();
        var userId = UserId.New();
        var repository = new InMemoryOrganizationUserRepository();
        repository.Users.Add(UserDto(organizationId, userId, [FleetyRoles.Dispatcher]));
        var service = new OrganizationUserService(
            new TestOrganizationContext(organizationId, userId, [FleetyRoles.Dispatcher]),
            repository,
            new InMemoryVehicleGroupRepository());

        var result = await service.ChangePasswordAsync(new("Current1!", "New1!", "Different1!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
        Assert.False(repository.ChangePasswordCalled);
    }

    private static OrganizationUserDto UserDto(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null,
        bool isActive = true) =>
        new(
            userId.Value,
            organizationId.Value,
            "Test User",
            $"{userId.Value:N}@example.test",
            isActive,
            roles,
            vehicleGroupIds ?? [],
            vehicleGroupIds is { Count: > 0 } ? "Restricted" : "All groups");

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<string> roles) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = userId;

        public IReadOnlyCollection<string> Roles { get; } = roles;

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryOrganizationUserRepository : IOrganizationUserRepository
    {
        public List<OrganizationUserDto> Users { get; } = [];

        public IReadOnlyCollection<Guid> LastReplacedVehicleGroupIds { get; private set; } = [];

        public bool ChangePasswordCalled { get; private set; }

        public Task<IReadOnlyCollection<OrganizationUserDto>> ListAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<OrganizationUserDto>>(
                Users.Where(user => user.OrganizationId == organizationId.Value).ToArray());

        public Task<OrganizationUserDto?> GetAsync(
            OrganizationId organizationId,
            UserId userId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Users.SingleOrDefault(user =>
                user.OrganizationId == organizationId.Value
                && user.Id == userId.Value));

        public Task<OrganizationUserDto?> CreateAsync(
            OrganizationId organizationId,
            string displayName,
            string email,
            string temporaryPassword,
            IReadOnlyCollection<string> roles,
            IReadOnlyCollection<Guid> vehicleGroupIds,
            CancellationToken cancellationToken)
        {
            var created = new OrganizationUserDto(
                Guid.NewGuid(),
                organizationId.Value,
                displayName,
                email,
                true,
                roles,
                vehicleGroupIds,
                vehicleGroupIds.Count == 0 ? "All groups" : "Restricted");
            Users.Add(created);
            return Task.FromResult<OrganizationUserDto?>(created);
        }

        public Task<IdentityOperationResult> UpdateDisplayNameAsync(
            OrganizationId organizationId,
            UserId userId,
            string displayName,
            CancellationToken cancellationToken)
        {
            Replace(organizationId, userId, user => user with { DisplayName = displayName });
            return Task.FromResult(IdentityOperationResult.Success());
        }

        public Task<IdentityOperationResult> SetActiveAsync(
            OrganizationId organizationId,
            UserId userId,
            bool isActive,
            CancellationToken cancellationToken)
        {
            Replace(organizationId, userId, user => user with { IsActive = isActive });
            return Task.FromResult(IdentityOperationResult.Success());
        }

        public Task<IdentityOperationResult> ReplaceRolesAsync(
            OrganizationId organizationId,
            UserId userId,
            IReadOnlyCollection<string> roles,
            CancellationToken cancellationToken)
        {
            Replace(organizationId, userId, user => user with { Roles = roles });
            return Task.FromResult(IdentityOperationResult.Success());
        }

        public Task<IdentityOperationResult> ReplaceVehicleGroupClaimsAsync(
            OrganizationId organizationId,
            UserId userId,
            IReadOnlyCollection<Guid> vehicleGroupIds,
            CancellationToken cancellationToken)
        {
            LastReplacedVehicleGroupIds = vehicleGroupIds;
            Replace(organizationId, userId, user => user with
            {
                VehicleGroupIds = vehicleGroupIds,
                VehicleGroupAccessSummary = vehicleGroupIds.Count == 0 ? "All groups" : "Restricted"
            });
            return Task.FromResult(IdentityOperationResult.Success());
        }

        public Task<IdentityOperationResult> ResetPasswordAsync(
            OrganizationId organizationId,
            UserId userId,
            string temporaryPassword,
            CancellationToken cancellationToken) =>
            Task.FromResult(IdentityOperationResult.Success());

        public Task<IdentityOperationResult> ChangePasswordAsync(
            OrganizationId organizationId,
            UserId userId,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken)
        {
            ChangePasswordCalled = true;
            return Task.FromResult(IdentityOperationResult.Success());
        }

        public Task<int> CountActiveOrganizationAdministratorsAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            var count = Users.Count(user =>
                user.OrganizationId == organizationId.Value
                && user.IsActive
                && user.Roles.Contains(FleetyRoles.OrganizationAdministrator));
            return Task.FromResult(count);
        }

        private void Replace(
            OrganizationId organizationId,
            UserId userId,
            Func<OrganizationUserDto, OrganizationUserDto> update)
        {
            var index = Users.FindIndex(user =>
                user.OrganizationId == organizationId.Value
                && user.Id == userId.Value);
            if (index >= 0)
            {
                Users[index] = update(Users[index]);
            }
        }
    }

    private sealed class InMemoryVehicleGroupRepository : IVehicleGroupRepository
    {
        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<VehicleGroup?>(null);

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>([]);

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
