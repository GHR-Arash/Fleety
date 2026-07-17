using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Identity;

public sealed class OrganizationUserService(
    ICurrentOrganizationContext currentOrganization,
    IOrganizationUserRepository users,
    IVehicleGroupRepository vehicleGroups,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<OrganizationUserDto>> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        var user = await users.GetAsync(
            currentOrganization.OrganizationId,
            currentOrganization.UserId,
            cancellationToken);

        return user is null
            ? ApplicationResult<OrganizationUserDto>.Failure(ApplicationError.NotFound("User was not found."))
            : ApplicationResult<OrganizationUserDto>.Success(user);
    }

    public async Task<ApplicationResult<IReadOnlyCollection<OrganizationUserDto>>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return ApplicationResult<IReadOnlyCollection<OrganizationUserDto>>.Failure(authorization);
        }

        return ApplicationResult<IReadOnlyCollection<OrganizationUserDto>>.Success(
            await users.ListAsync(currentOrganization.OrganizationId, cancellationToken));
    }

    public async Task<ApplicationResult<OrganizationUserDto>> CreateAsync(
        CreateOrganizationUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAdminUserRequestAsync(
            request.DisplayName,
            request.Email,
            request.Roles,
            request.VehicleGroupIds,
            requirePassword: true,
            request.TemporaryPassword,
            cancellationToken);
        if (validation is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(validation);
        }

        var roles = NormalizeRoles(request.Roles);
        var vehicleGroupIds = NormalizeVehicleGroupIds(roles, request.VehicleGroupIds);
        var created = await users.CreateAsync(
            currentOrganization.OrganizationId,
            request.DisplayName.Trim(),
            request.Email.Trim(),
            request.TemporaryPassword,
            roles,
            vehicleGroupIds,
            cancellationToken);
        if (created is null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Conflict("User could not be created."));
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserCreated,
            created.Id,
            new Dictionary<string, object?>
            {
                ["email"] = created.Email,
                ["roles"] = created.Roles,
                ["vehicleGroupIds"] = created.VehicleGroupIds,
                ["isActive"] = created.IsActive
            },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return ApplicationResult<OrganizationUserDto>.Success(created);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> UpdateAsync(
        UpdateOrganizationUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(authorization);
        }

        var displayName = ValidateDisplayName(request.DisplayName);
        if (displayName is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(displayName);
        }

        var userId = new UserId(request.UserId);
        var result = await users.UpdateDisplayNameAsync(
            currentOrganization.OrganizationId,
            userId,
            request.DisplayName.Trim(),
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserUpdated,
            request.UserId,
            new Dictionary<string, object?> { ["displayName"] = request.DisplayName.Trim() },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(userId, cancellationToken);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> ChangeStatusAsync(
        ChangeOrganizationUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(authorization);
        }

        var userId = new UserId(request.UserId);
        if (!request.IsActive && userId == currentOrganization.UserId
            && await users.CountActiveOrganizationAdministratorsAsync(currentOrganization.OrganizationId, cancellationToken) <= 1)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Conflict("The last active organization administrator cannot be deactivated."));
        }

        var result = await users.SetActiveAsync(
            currentOrganization.OrganizationId,
            userId,
            request.IsActive,
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserStatusChanged,
            request.UserId,
            new Dictionary<string, object?> { ["isActive"] = request.IsActive },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(userId, cancellationToken);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> ChangeRolesAsync(
        ChangeOrganizationUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAdminUserRequestAsync(
            displayName: "not-used",
            email: "placeholder@example.test",
            request.Roles,
            vehicleGroupIds: [],
            requirePassword: false,
            password: null,
            cancellationToken);
        if (validation is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(validation);
        }

        var userId = new UserId(request.UserId);
        var existing = await users.GetAsync(currentOrganization.OrganizationId, userId, cancellationToken);
        if (existing is null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ApplicationError.NotFound("User was not found."));
        }

        var roles = NormalizeRoles(request.Roles);
        if (existing.Roles.Contains(FleetyRoles.OrganizationAdministrator)
            && !roles.Contains(FleetyRoles.OrganizationAdministrator)
            && existing.IsActive
            && await users.CountActiveOrganizationAdministratorsAsync(currentOrganization.OrganizationId, cancellationToken) <= 1)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Conflict("The last active organization administrator cannot lose administrator access."));
        }

        var result = await users.ReplaceRolesAsync(currentOrganization.OrganizationId, userId, roles, cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        if (roles.Contains(FleetyRoles.OrganizationAdministrator))
        {
            await users.ReplaceVehicleGroupClaimsAsync(currentOrganization.OrganizationId, userId, [], cancellationToken);
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserRolesChanged,
            request.UserId,
            new Dictionary<string, object?> { ["roles"] = roles },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(userId, cancellationToken);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> ChangeVehicleGroupsAsync(
        ChangeOrganizationUserVehicleGroupsRequest request,
        CancellationToken cancellationToken = default)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(authorization);
        }

        var userId = new UserId(request.UserId);
        var existing = await users.GetAsync(currentOrganization.OrganizationId, userId, cancellationToken);
        if (existing is null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ApplicationError.NotFound("User was not found."));
        }

        if (existing.Roles.Contains(FleetyRoles.OrganizationAdministrator))
        {
            request = request with { VehicleGroupIds = [] };
        }
        else if (!await VehicleGroupsExistAsync(request.VehicleGroupIds, cancellationToken))
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Validation("One or more vehicle groups are invalid."));
        }

        var result = await users.ReplaceVehicleGroupClaimsAsync(
            currentOrganization.OrganizationId,
            userId,
            request.VehicleGroupIds.Distinct().ToArray(),
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserVehicleGroupsChanged,
            request.UserId,
            new Dictionary<string, object?> { ["vehicleGroupIds"] = request.VehicleGroupIds },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(userId, cancellationToken);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> ResetPasswordAsync(
        ResetOrganizationUserPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(authorization);
        }

        if (string.IsNullOrWhiteSpace(request.TemporaryPassword))
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Validation("Temporary password is required."));
        }

        var userId = new UserId(request.UserId);
        var result = await users.ResetPasswordAsync(
            currentOrganization.OrganizationId,
            userId,
            request.TemporaryPassword,
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        await RecordUserAuditAsync(
            AuditActions.OrganizationUserPasswordReset,
            request.UserId,
            new Dictionary<string, object?> { ["passwordReset"] = true },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(userId, cancellationToken);
    }

    public async Task<ApplicationResult<OrganizationUserDto>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NewPassword != request.ConfirmNewPassword)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(
                ApplicationError.Validation("New password and confirmation must match."));
        }

        var result = await users.ChangePasswordAsync(
            currentOrganization.OrganizationId,
            currentOrganization.UserId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApplicationResult<OrganizationUserDto>.Failure(ToError(result));
        }

        await auditWriter.RecordAsync(
            AuditActions.AccountPasswordChanged,
            AuditTargetTypes.Account,
            currentOrganization.UserId.Value,
            new Dictionary<string, object?> { ["passwordChanged"] = true },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(currentOrganization.UserId, cancellationToken);
    }

    public IReadOnlyCollection<string> ListRoles() => FleetyRoles.All.ToArray();

    private async Task<ApplicationError?> ValidateAdminUserRequestAsync(
        string displayName,
        string email,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Guid> vehicleGroupIds,
        bool requirePassword,
        string? password,
        CancellationToken cancellationToken)
    {
        var authorization = RequireAdministrator();
        if (authorization is not null)
        {
            return authorization;
        }

        var displayNameError = ValidateDisplayName(displayName);
        if (displayNameError is not null && displayName != "not-used")
        {
            return displayNameError;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return ApplicationError.Validation("Email is required.");
        }

        if (requirePassword && string.IsNullOrWhiteSpace(password))
        {
            return ApplicationError.Validation("Temporary password is required.");
        }

        var normalizedRoles = NormalizeRoles(roles);
        if (normalizedRoles.Count == 0)
        {
            return ApplicationError.Validation("At least one role is required.");
        }

        if (normalizedRoles.Any(role => !FleetyRoles.All.Contains(role)))
        {
            return ApplicationError.Validation("One or more roles are invalid.");
        }

        if (!normalizedRoles.Contains(FleetyRoles.OrganizationAdministrator)
            && !await VehicleGroupsExistAsync(vehicleGroupIds, cancellationToken))
        {
            return ApplicationError.Validation("One or more vehicle groups are invalid.");
        }

        return null;
    }

    private async Task<bool> VehicleGroupsExistAsync(
        IReadOnlyCollection<Guid> vehicleGroupIds,
        CancellationToken cancellationToken)
    {
        if (vehicleGroupIds.Count == 0)
        {
            return true;
        }

        var groups = await vehicleGroups.ListByOrganizationAsync(currentOrganization.OrganizationId, cancellationToken);
        var validIds = groups.Select(group => group.Id.Value).ToHashSet();
        return vehicleGroupIds.All(validIds.Contains);
    }

    private async Task<ApplicationResult<OrganizationUserDto>> ReadUpdatedAsync(
        UserId userId,
        CancellationToken cancellationToken)
    {
        var updated = await users.GetAsync(currentOrganization.OrganizationId, userId, cancellationToken);
        return updated is null
            ? ApplicationResult<OrganizationUserDto>.Failure(ApplicationError.NotFound("User was not found."))
            : ApplicationResult<OrganizationUserDto>.Success(updated);
    }

    private Task RecordUserAuditAsync(
        string action,
        Guid userId,
        IReadOnlyDictionary<string, object?> metadata,
        CancellationToken cancellationToken) =>
        auditWriter.RecordAsync(
            action,
            AuditTargetTypes.OrganizationUser,
            userId,
            metadata,
            cancellationToken);

    private ApplicationError? RequireAdministrator() =>
        currentOrganization.Roles.Contains(FleetyRoles.OrganizationAdministrator)
            ? null
            : ApplicationError.Forbidden("Organization administrator access is required.");

    private static ApplicationError? ValidateDisplayName(string displayName) =>
        string.IsNullOrWhiteSpace(displayName)
            ? ApplicationError.Validation("Display name is required.")
            : null;

    private static IReadOnlyCollection<string> NormalizeRoles(IReadOnlyCollection<string> roles) =>
        roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    private static IReadOnlyCollection<Guid> NormalizeVehicleGroupIds(
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Guid> vehicleGroupIds) =>
        roles.Contains(FleetyRoles.OrganizationAdministrator)
            ? []
            : vehicleGroupIds.Where(id => id != Guid.Empty).Distinct().ToArray();

    private static ApplicationError ToError(IdentityOperationResult result) =>
        ApplicationError.Validation(string.Join(" ", result.Errors));
}
