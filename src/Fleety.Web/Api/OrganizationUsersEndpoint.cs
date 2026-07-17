using Fleety.Application.Common;
using Fleety.Application.Identity;

namespace Fleety.Web.Api;

public static class OrganizationUsersEndpoint
{
    public static IEndpointRouteBuilder MapOrganizationUsersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/users").RequireAuthorization();

        users.MapGet("/", async (OrganizationUserService service, CancellationToken cancellationToken) =>
            ToHttpResult(await service.ListAsync(cancellationToken)));

        users.MapPost("/", async (
            CreateOrganizationUserRequest request,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.CreateAsync(request, cancellationToken), created: true));

        users.MapGet("/{userId:guid}", async (
            Guid userId,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
        {
            var usersResult = await service.ListAsync(cancellationToken);
            if (!usersResult.IsSuccess)
            {
                return ToHttpResult(usersResult);
            }

            var user = usersResult.Value.SingleOrDefault(candidate => candidate.Id == userId);
            return user is null ? Results.NotFound() : Results.Ok(user);
        });

        users.MapPatch("/{userId:guid}", async (
            Guid userId,
            UpdateOrganizationUserBody body,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.UpdateAsync(new(userId, body.DisplayName), cancellationToken)));

        users.MapPatch("/{userId:guid}/status", async (
            Guid userId,
            ChangeOrganizationUserStatusBody body,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.ChangeStatusAsync(new(userId, body.IsActive), cancellationToken)));

        users.MapPatch("/{userId:guid}/roles", async (
            Guid userId,
            ChangeOrganizationUserRolesBody body,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.ChangeRolesAsync(new(userId, body.Roles), cancellationToken)));

        users.MapPatch("/{userId:guid}/vehicle-groups", async (
            Guid userId,
            ChangeOrganizationUserVehicleGroupsBody body,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.ChangeVehicleGroupsAsync(new(userId, body.VehicleGroupIds), cancellationToken)));

        users.MapPost("/{userId:guid}/reset-password", async (
            Guid userId,
            ResetOrganizationUserPasswordBody body,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.ResetPasswordAsync(new(userId, body.TemporaryPassword), cancellationToken)));

        endpoints.MapGet("/api/roles", (OrganizationUserService service) => Results.Ok(service.ListRoles()))
            .RequireAuthorization();

        endpoints.MapPost("/api/account/change-password", async (
            ChangePasswordRequest request,
            OrganizationUserService service,
            CancellationToken cancellationToken) =>
            ToHttpResult(await service.ChangePasswordAsync(request, cancellationToken)))
            .RequireAuthorization();

        return endpoints;
    }

    private static IResult ToHttpResult(ApplicationResult<IReadOnlyCollection<OrganizationUserDto>> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : ToErrorResult(result.Error);

    private static IResult ToHttpResult(
        ApplicationResult<OrganizationUserDto> result,
        bool created = false)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/users/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(ApplicationError? error) =>
        error?.Code switch
        {
            "validation_error" => Results.BadRequest(error),
            "conflict" => Results.Conflict(error),
            "not_found" => Results.NotFound(error),
            "forbidden" => Results.Forbid(),
            _ => Results.Problem(error?.Message)
        };

    public sealed record UpdateOrganizationUserBody(string DisplayName);

    public sealed record ChangeOrganizationUserStatusBody(bool IsActive);

    public sealed record ChangeOrganizationUserRolesBody(IReadOnlyCollection<string> Roles);

    public sealed record ChangeOrganizationUserVehicleGroupsBody(IReadOnlyCollection<Guid> VehicleGroupIds);

    public sealed record ResetOrganizationUserPasswordBody(string TemporaryPassword);
}
