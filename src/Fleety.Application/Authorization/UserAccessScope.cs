using Fleety.Domain.Identity;

namespace Fleety.Application.Authorization;

public sealed record UserAccessScope(
    OrganizationId OrganizationId,
    UserId UserId,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<Guid> VehicleGroupIds);
