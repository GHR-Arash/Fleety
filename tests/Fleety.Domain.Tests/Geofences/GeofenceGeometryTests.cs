using Fleety.Domain.Geofences;

namespace Fleety.Domain.Tests.Geofences;

public sealed class GeofenceGeometryTests
{
    private static readonly GeofenceId GeofenceId = GeofenceId.New();

    [Fact]
    public void ContainsPoint_ReturnsTrueForInsidePoint()
    {
        Assert.True(GeofenceGeometry.ContainsPoint(Square(), 35.05, 51.05));
    }

    [Fact]
    public void ContainsPoint_ReturnsFalseForOutsidePoint()
    {
        Assert.False(GeofenceGeometry.ContainsPoint(Square(), 35.2, 51.05));
    }

    [Fact]
    public void ContainsPoint_TreatsEdgeAsInside()
    {
        Assert.True(GeofenceGeometry.ContainsPoint(Square(), 35.0, 51.05));
    }

    [Fact]
    public void ContainsPoint_TreatsVertexAsInside()
    {
        Assert.True(GeofenceGeometry.ContainsPoint(Square(), 35.0, 51.0));
    }

    private static IReadOnlyList<GeofencePolygonVertex> Square() =>
    [
        new(GeofenceId, 0, 35.0, 51.0),
        new(GeofenceId, 1, 35.0, 51.1),
        new(GeofenceId, 2, 35.1, 51.1),
        new(GeofenceId, 3, 35.1, 51.0)
    ];
}
