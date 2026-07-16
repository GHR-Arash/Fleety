using System.Security.Claims;
using Fleety.Application.Authorization;
using Fleety.Domain.Identity;

namespace Fleety.Web.Authorization;

public sealed class HttpCurrentOrganizationContext(IHttpContextAccessor httpContextAccessor)
    : ICurrentOrganizationContext
{
    public OrganizationId OrganizationId => new(GetRequiredGuidClaim(FleetyClaimTypes.OrganizationId));

    public UserId UserId => new(GetRequiredGuidClaim(ClaimTypes.NameIdentifier));

    public IReadOnlyCollection<string> Roles =>
        User.Claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToArray();

    public IReadOnlyCollection<Guid> VehicleGroupIds =>
        User.Claims
            .Where(claim => claim.Type == FleetyClaimTypes.VehicleGroupId)
            .Select(claim => Guid.TryParse(claim.Value, out var value) ? value : Guid.Empty)
            .Where(value => value != Guid.Empty)
            .ToArray();

    private ClaimsPrincipal User =>
        httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("No HTTP context is available.");

    private Guid GetRequiredGuidClaim(string claimType)
    {
        var value = User.FindFirstValue(claimType);

        if (!Guid.TryParse(value, out var id))
        {
            throw new InvalidOperationException($"Required claim '{claimType}' is missing or invalid.");
        }

        return id;
    }
}
