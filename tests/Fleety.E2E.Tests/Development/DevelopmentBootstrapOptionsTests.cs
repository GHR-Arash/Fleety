using Fleety.Web.Development;

namespace Fleety.E2E.Tests.Development;

public sealed class DevelopmentBootstrapOptionsTests
{
    [Fact]
    public void Validate_AcceptsCompleteOptions()
    {
        var options = new DevelopmentBootstrapOptions
        {
            OrganizationName = "Fleety Local",
            OrganizationTimezone = "UTC",
            AdminEmail = "admin@fleety.local",
            AdminDisplayName = "Local Admin",
            AdminPassword = "LocalDev123!"
        };

        Assert.Empty(options.Validate());
    }

    [Fact]
    public void Validate_RejectsMissingRequiredValues()
    {
        var options = new DevelopmentBootstrapOptions();

        var errors = options.Validate();

        Assert.Contains(errors, error => error.Contains("organization name", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("admin email", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("admin display name", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("admin password", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsShortPassword()
    {
        var options = new DevelopmentBootstrapOptions
        {
            OrganizationName = "Fleety Local",
            OrganizationTimezone = "UTC",
            AdminEmail = "admin@fleety.local",
            AdminDisplayName = "Local Admin",
            AdminPassword = "short"
        };

        var errors = options.Validate();

        Assert.Contains(errors, error => error.Contains("at least 12 characters", StringComparison.OrdinalIgnoreCase));
    }
}
