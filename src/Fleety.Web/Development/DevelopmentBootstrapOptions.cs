namespace Fleety.Web.Development;

public sealed class DevelopmentBootstrapOptions
{
    public const string SectionName = "DevelopmentBootstrap";

    public string OrganizationName { get; set; } = string.Empty;

    public string OrganizationTimezone { get; set; } = "UTC";

    public string AdminEmail { get; set; } = string.Empty;

    public string AdminDisplayName { get; set; } = string.Empty;

    public string AdminPassword { get; set; } = string.Empty;

    public IReadOnlyCollection<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(OrganizationName))
        {
            errors.Add("Development bootstrap organization name is required.");
        }

        if (string.IsNullOrWhiteSpace(OrganizationTimezone))
        {
            errors.Add("Development bootstrap organization timezone is required.");
        }

        if (string.IsNullOrWhiteSpace(AdminEmail))
        {
            errors.Add("Development bootstrap admin email is required.");
        }

        if (string.IsNullOrWhiteSpace(AdminDisplayName))
        {
            errors.Add("Development bootstrap admin display name is required.");
        }

        if (string.IsNullOrWhiteSpace(AdminPassword))
        {
            errors.Add("Development bootstrap admin password is required.");
        }
        else if (AdminPassword.Length < 12)
        {
            errors.Add("Development bootstrap admin password must be at least 12 characters.");
        }

        return errors;
    }
}
