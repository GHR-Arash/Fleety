using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Fleet;

public sealed class VehicleGroupTests
{
    [Fact]
    public void Constructor_CreatesActiveGroupForOrganization()
    {
        var organizationId = OrganizationId.New();

        var group = new VehicleGroup(
            VehicleGroupId.New(),
            organizationId,
            "Dispatch North",
            "Morning shift vehicles");

        Assert.Equal(organizationId, group.OrganizationId);
        Assert.Equal("Dispatch North", group.Name);
        Assert.Equal("Morning shift vehicles", group.Description);
        Assert.Equal(VehicleGroupStatuses.Active, group.Status);
        Assert.NotEqual(default, group.CreatedAt);
        Assert.Equal(group.CreatedAt, group.UpdatedAt);
    }

    [Fact]
    public void Constructor_RejectsBlankName()
    {
        Assert.Throws<ArgumentException>(() =>
            new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), " "));
    }

    [Fact]
    public void Constructor_RejectsNameOverMaximumLength()
    {
        var name = new string('x', VehicleGroup.NameMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), name));
    }

    [Fact]
    public void VehicleGroupId_NewCreatesValue()
    {
        Assert.NotEqual(Guid.Empty, VehicleGroupId.New().Value);
    }
}
