using Fleety.Domain.Identity;

namespace Fleety.Application.Authorization;

public interface ICurrentOrganizationContext
{
    OrganizationId OrganizationId { get; }

    UserId UserId { get; }

    IReadOnlyCollection<string> Roles { get; }

    IReadOnlyCollection<Guid> VehicleGroupIds { get; }
}
