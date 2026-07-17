using Fleety.Domain.Identity;

namespace Fleety.Application.Identity;

public interface IOrganizationUserRepository
{
    Task<IReadOnlyCollection<OrganizationUserDto>> ListAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);

    Task<OrganizationUserDto?> GetAsync(
        OrganizationId organizationId,
        UserId userId,
        CancellationToken cancellationToken);

    Task<OrganizationUserDto?> CreateAsync(
        OrganizationId organizationId,
        string displayName,
        string email,
        string temporaryPassword,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Guid> vehicleGroupIds,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> UpdateDisplayNameAsync(
        OrganizationId organizationId,
        UserId userId,
        string displayName,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> SetActiveAsync(
        OrganizationId organizationId,
        UserId userId,
        bool isActive,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ReplaceRolesAsync(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ReplaceVehicleGroupClaimsAsync(
        OrganizationId organizationId,
        UserId userId,
        IReadOnlyCollection<Guid> vehicleGroupIds,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ResetPasswordAsync(
        OrganizationId organizationId,
        UserId userId,
        string temporaryPassword,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ChangePasswordAsync(
        OrganizationId organizationId,
        UserId userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);

    Task<int> CountActiveOrganizationAdministratorsAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken);
}
