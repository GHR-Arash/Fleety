namespace Fleety.Application.Identity;

public sealed record OrganizationUserDto(
    Guid Id,
    Guid OrganizationId,
    string DisplayName,
    string Email,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<Guid> VehicleGroupIds,
    string VehicleGroupAccessSummary);

public sealed record OrganizationSettingsDto(
    Guid OrganizationId,
    string Name,
    string DefaultTimezone);

public sealed record CreateOrganizationUserRequest(
    string DisplayName,
    string Email,
    string TemporaryPassword,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record UpdateOrganizationUserRequest(
    Guid UserId,
    string DisplayName);

public sealed record ChangeOrganizationUserStatusRequest(
    Guid UserId,
    bool IsActive);

public sealed record ChangeOrganizationUserRolesRequest(
    Guid UserId,
    IReadOnlyCollection<string> Roles);

public sealed record ChangeOrganizationUserVehicleGroupsRequest(
    Guid UserId,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record ResetOrganizationUserPasswordRequest(
    Guid UserId,
    string TemporaryPassword);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record UpdateOrganizationSettingsRequest(
    string Name,
    string DefaultTimezone);

public sealed record IdentityOperationResult(
    bool Succeeded,
    IReadOnlyCollection<string> Errors)
{
    public static IdentityOperationResult Success() => new(true, []);

    public static IdentityOperationResult Failure(IReadOnlyCollection<string> errors) => new(false, errors);
}
