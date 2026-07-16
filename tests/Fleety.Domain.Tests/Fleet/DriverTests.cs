using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Fleet;

public sealed class DriverTests
{
    [Fact]
    public void Constructor_CreatesActiveDriverForOrganization()
    {
        var organizationId = OrganizationId.New();

        var driver = new Driver(
            DriverId.New(),
            organizationId,
            " Jane Driver ",
            " jane@example.com ",
            " 555-0100 ",
            " LIC-1 ",
            new DateOnly(2028, 1, 1));

        Assert.Equal(organizationId, driver.OrganizationId);
        Assert.Equal("Jane Driver", driver.DisplayName);
        Assert.Equal("jane@example.com", driver.Email);
        Assert.Equal("555-0100", driver.PhoneNumber);
        Assert.Equal("LIC-1", driver.LicenseNumber);
        Assert.Equal(DriverStatuses.Active, driver.Status);
    }

    [Fact]
    public void Constructor_RejectsBlankDisplayName()
    {
        Assert.Throws<ArgumentException>(() =>
            new Driver(DriverId.New(), OrganizationId.New(), " "));
    }

    [Fact]
    public void SuspendAndActivate_ChangeStatus()
    {
        var driver = new Driver(DriverId.New(), OrganizationId.New(), "Jane Driver");

        driver.Suspend();
        Assert.Equal(DriverStatuses.Suspended, driver.Status);

        driver.Activate();
        Assert.Equal(DriverStatuses.Active, driver.Status);
    }

    [Fact]
    public void Archive_PreventsLaterChanges()
    {
        var driver = new Driver(DriverId.New(), OrganizationId.New(), "Jane Driver");

        driver.Archive();

        Assert.True(driver.IsArchived);
        Assert.Equal(DriverStatuses.Archived, driver.Status);
        Assert.NotNull(driver.ArchivedAt);
        Assert.Throws<InvalidOperationException>(() => driver.Suspend());
        Assert.Throws<InvalidOperationException>(() => driver.UpdateProfile("New Name"));
    }
}
