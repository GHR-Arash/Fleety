using Fleety.Application.Authorization;

namespace Fleety.Web.Api;

public static class MeEndpoint
{
    public static IEndpointRouteBuilder MapMeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/me", (ICurrentOrganizationContext current) => Results.Ok(new
            {
                organizationId = current.OrganizationId.Value,
                userId = current.UserId.Value,
                roles = current.Roles,
                vehicleGroupIds = current.VehicleGroupIds
            }))
            .RequireAuthorization();

        return endpoints;
    }
}
