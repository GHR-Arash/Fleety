using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Fleet;

public sealed class VehicleTests
{
    [Fact]
    public void Constructor_CreatesActiveVehicleForOrganizationAndGroup()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();

        var vehicle = new Vehicle(
            VehicleId.New(),
            organizationId,
            groupId,
            " ABC-123 ",
            manufacturer: "Ford",
            model: "Transit",
            productionYear: 2024,
            odometer: 1200);

        Assert.Equal(organizationId, vehicle.OrganizationId);
        Assert.Equal(groupId, vehicle.VehicleGroupId);
        Assert.Equal("ABC-123", vehicle.PlateNumber);
        Assert.Equal("Ford", vehicle.Manufacturer);
        Assert.Equal("Transit", vehicle.Model);
        Assert.Equal(2024, vehicle.ProductionYear);
        Assert.Equal(1200, vehicle.Odometer);
        Assert.Equal(VehicleStatuses.Active, vehicle.Status);
        Assert.False(vehicle.IsArchived);
    }

    [Fact]
    public void Constructor_RejectsBlankPlateNumber()
    {
        Assert.Throws<ArgumentException>(() =>
            new Vehicle(VehicleId.New(), OrganizationId.New(), VehicleGroupId.New(), " "));
    }

    [Fact]
    public void Archive_MarksVehicleArchived()
    {
        var vehicle = new Vehicle(
            VehicleId.New(),
            OrganizationId.New(),
            VehicleGroupId.New(),
            "ABC-123");

        vehicle.Archive();

        Assert.True(vehicle.IsArchived);
        Assert.Equal(VehicleStatuses.Archived, vehicle.Status);
        Assert.NotNull(vehicle.ArchivedAt);
    }

    [Fact]
    public void UpdateDetails_RejectsArchivedVehicle()
    {
        var vehicle = new Vehicle(
            VehicleId.New(),
            OrganizationId.New(),
            VehicleGroupId.New(),
            "ABC-123");
        vehicle.Archive();

        Assert.Throws<InvalidOperationException>(() =>
            vehicle.UpdateDetails(VehicleGroupId.New(), "XYZ-789"));
    }
}
