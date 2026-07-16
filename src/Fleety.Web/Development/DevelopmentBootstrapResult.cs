namespace Fleety.Web.Development;

public sealed record DevelopmentBootstrapResult(
    Guid OrganizationId,
    string OrganizationName,
    Guid AdminUserId,
    string AdminEmail,
    IReadOnlyCollection<string> Roles);
