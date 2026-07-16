using Microsoft.AspNetCore.Identity;

namespace Fleety.Infrastructure.Identity;

public sealed class FleetyUser : IdentityUser<Guid>
{
    public Guid OrganizationId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
