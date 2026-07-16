using System.Security.Claims;
using Fleety.Application.Authorization;

namespace Fleety.Web.Realtime;

public sealed record LiveTrackingUserAccess(
    Guid OrganizationId,
    Guid UserId,
    IReadOnlyCollection<Guid> VehicleGroupIds)
{
    public bool HasFullOrganizationAccess => VehicleGroupIds.Count == 0;

    public bool CanAccessVehicleGroup(Guid vehicleGroupId) =>
        HasFullOrganizationAccess || VehicleGroupIds.Contains(vehicleGroupId);

    public static LiveTrackingUserAccess FromClaims(ClaimsPrincipal user)
    {
        var organizationId = ReadRequiredGuid(user, FleetyClaimTypes.OrganizationId);
        var userId = ReadRequiredGuid(user, ClaimTypes.NameIdentifier);
        var groupIds = user.Claims
            .Where(claim => claim.Type == FleetyClaimTypes.VehicleGroupId)
            .Select(claim => Guid.TryParse(claim.Value, out var value) ? value : Guid.Empty)
            .Where(value => value != Guid.Empty)
            .ToArray();

        return new LiveTrackingUserAccess(organizationId, userId, groupIds);
    }

    private static Guid ReadRequiredGuid(ClaimsPrincipal user, string claimType)
    {
        var value = user.FindFirstValue(claimType);
        if (!Guid.TryParse(value, out var id))
        {
            throw new InvalidOperationException($"Required claim '{claimType}' is missing or invalid.");
        }

        return id;
    }
}
