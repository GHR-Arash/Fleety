using Fleety.Application.Common;
using Fleety.Application.Identity;

namespace Fleety.Web.Api;

public static class OrganizationEndpoint
{
    public static IEndpointRouteBuilder MapOrganizationEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/organization")
            .RequireAuthorization();

        group.MapGet("/", async (
            OrganizationSettingsService organizations,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organizations.GetAsync(cancellationToken)));

        group.MapPatch("/", async (
            UpdateOrganizationSettingsRequest request,
            OrganizationSettingsService organizations,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organizations.UpdateAsync(request, cancellationToken)));

        return endpoints;
    }

    private static IResult ToHttpResult(ApplicationResult<OrganizationSettingsDto> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "validation_error" => Results.BadRequest(result.Error),
            "not_found" => Results.NotFound(result.Error),
            "forbidden" => Results.Forbid(),
            _ => Results.Problem(result.Error?.Message)
        };
    }
}
