using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Geofences;

public sealed class GeofenceTests
{
    [Fact]
    public void Constructor_CreatesActiveCircleGeofence()
    {
        var groupId = VehicleGroupId.New();

        var geofence = NewGeofence(groupId);

        Assert.Equal("Depot", geofence.Name);
        Assert.Equal("Depot", geofence.Category);
        Assert.Equal(GeofenceShapeTypes.Circle, geofence.ShapeType);
        Assert.Equal(GeofenceStatuses.Active, geofence.Status);
        Assert.Equal(35.6892, geofence.CenterLatitude);
        Assert.Equal(51.3890, geofence.CenterLongitude);
        Assert.Equal(250, geofence.RadiusMeters);
        Assert.Empty(geofence.PolygonVertices);
        Assert.Contains(geofence.VehicleGroupAssignments, assignment => assignment.VehicleGroupId == groupId);
    }

    [Fact]
    public void CreatePolygon_CreatesActivePolygonGeofence()
    {
        var groupId = VehicleGroupId.New();

        var geofence = NewPolygonGeofence(groupId);

        Assert.Equal("Depot", geofence.Name);
        Assert.Equal(GeofenceShapeTypes.Polygon, geofence.ShapeType);
        Assert.Equal(GeofenceStatuses.Active, geofence.Status);
        Assert.Null(geofence.CenterLatitude);
        Assert.Null(geofence.CenterLongitude);
        Assert.Null(geofence.RadiusMeters);
        Assert.Equal([0, 1, 2, 3], geofence.PolygonVertices.Select(vertex => vertex.Sequence));
        Assert.Contains(geofence.VehicleGroupAssignments, assignment => assignment.VehicleGroupId == groupId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string name)
    {
        Assert.Throws<ArgumentException>(() => NewGeofence(name: name));
    }

    [Theory]
    [InlineData(91, 51, 250)]
    [InlineData(35, 181, 250)]
    [InlineData(35, 51, 0)]
    [InlineData(double.NaN, 51, 250)]
    public void Constructor_RejectsInvalidGeometry(double latitude, double longitude, double radius)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewGeofence(
            centerLatitude: latitude,
            centerLongitude: longitude,
            radiusMeters: radius));
    }

    [Fact]
    public void Constructor_RejectsEmptyVehicleGroups()
    {
        Assert.Throws<ArgumentException>(() => NewGeofence(vehicleGroupIds: []));
    }

    [Fact]
    public void CreatePolygon_RejectsInvalidVertexCount()
    {
        Assert.Throws<ArgumentException>(() => NewPolygonGeofence(vertices:
        [
            new(35.0, 51.0),
            new(35.1, 51.1)
        ]));
    }

    [Fact]
    public void CreatePolygon_RejectsInvalidVertexCoordinates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewPolygonGeofence(vertices:
        [
            new(35.0, 51.0),
            new(91.0, 51.1),
            new(35.2, 51.2)
        ]));
    }

    [Fact]
    public void CreatePolygon_RejectsDuplicateConsecutiveVertices()
    {
        Assert.Throws<ArgumentException>(() => NewPolygonGeofence(vertices:
        [
            new(35.0, 51.0),
            new(35.0, 51.0),
            new(35.1, 51.1)
        ]));
    }

    [Fact]
    public void CreatePolygon_RejectsSelfIntersectingVertices()
    {
        Assert.Throws<ArgumentException>(() => NewPolygonGeofence(vertices:
        [
            new(35.0, 51.0),
            new(36.0, 52.0),
            new(35.0, 52.0),
            new(36.0, 51.0)
        ]));
    }

    [Fact]
    public void UpdateDetails_ReplacesDetailsAndDeduplicatesVehicleGroups()
    {
        var groupId = VehicleGroupId.New();
        var otherGroupId = VehicleGroupId.New();
        var geofence = NewGeofence(groupId);

        geofence.UpdateDetails(
            " Yard ",
            " Service ",
            36,
            52,
            500,
            [otherGroupId, otherGroupId]);

        Assert.Equal("Yard", geofence.Name);
        Assert.Equal("Service", geofence.Category);
        Assert.Equal(36, geofence.CenterLatitude);
        Assert.Equal(52, geofence.CenterLongitude);
        Assert.Equal(500, geofence.RadiusMeters);
        Assert.Empty(geofence.PolygonVertices);
        var assignment = Assert.Single(geofence.VehicleGroupAssignments);
        Assert.Equal(otherGroupId, assignment.VehicleGroupId);
    }

    [Fact]
    public void UpdatePolygonDetails_ReplacesDetailsAndVertices()
    {
        var groupId = VehicleGroupId.New();
        var otherGroupId = VehicleGroupId.New();
        var geofence = NewPolygonGeofence(groupId);

        geofence.UpdatePolygonDetails(
            " Yard ",
            " Service ",
            [
                new(36.0, 52.0),
                new(36.0, 52.1),
                new(36.1, 52.1),
                new(36.1, 52.0)
            ],
            [otherGroupId, otherGroupId]);

        Assert.Equal("Yard", geofence.Name);
        Assert.Equal("Service", geofence.Category);
        Assert.Equal(GeofenceShapeTypes.Polygon, geofence.ShapeType);
        Assert.Null(geofence.CenterLatitude);
        Assert.Equal(4, geofence.PolygonVertices.Count);
        var assignment = Assert.Single(geofence.VehicleGroupAssignments);
        Assert.Equal(otherGroupId, assignment.VehicleGroupId);
    }

    [Fact]
    public void UpdateCircleDetails_ReplacesPolygonGeometry()
    {
        var geofence = NewPolygonGeofence();

        geofence.UpdateDetails(
            "Circle",
            "Depot",
            36,
            52,
            500,
            [VehicleGroupId.New()]);

        Assert.Equal(GeofenceShapeTypes.Circle, geofence.ShapeType);
        Assert.Equal(36, geofence.CenterLatitude);
        Assert.Equal(52, geofence.CenterLongitude);
        Assert.Equal(500, geofence.RadiusMeters);
        Assert.Empty(geofence.PolygonVertices);
    }

    [Fact]
    public void ChangeStatus_SupportsInactiveAndActive()
    {
        var geofence = NewGeofence();

        geofence.ChangeStatus(GeofenceStatuses.Inactive);
        Assert.Equal(GeofenceStatuses.Inactive, geofence.Status);

        geofence.ChangeStatus(GeofenceStatuses.Active);
        Assert.Equal(GeofenceStatuses.Active, geofence.Status);
    }

    [Fact]
    public void Archive_MarksGeofenceArchived()
    {
        var geofence = NewGeofence();

        geofence.Archive();

        Assert.True(geofence.IsArchived);
        Assert.NotNull(geofence.ArchivedAt);
    }

    private static Geofence NewGeofence(
        VehicleGroupId? vehicleGroupId = null,
        string name = "Depot",
        double centerLatitude = 35.6892,
        double centerLongitude = 51.3890,
        double radiusMeters = 250,
        IReadOnlyCollection<VehicleGroupId>? vehicleGroupIds = null)
    {
        return new Geofence(
            GeofenceId.New(),
            OrganizationId.New(),
            name,
            "Depot",
            centerLatitude,
            centerLongitude,
            radiusMeters,
            vehicleGroupIds ?? [vehicleGroupId ?? VehicleGroupId.New()]);
    }

    private static Geofence NewPolygonGeofence(
        VehicleGroupId? vehicleGroupId = null,
        IReadOnlyCollection<GeofencePolygonCoordinate>? vertices = null)
    {
        return Geofence.CreatePolygon(
            GeofenceId.New(),
            OrganizationId.New(),
            "Depot",
            "Depot",
            vertices ??
            [
                new(35.0, 51.0),
                new(35.0, 51.1),
                new(35.1, 51.1),
                new(35.1, 51.0)
            ],
            [vehicleGroupId ?? VehicleGroupId.New()]);
    }
}
