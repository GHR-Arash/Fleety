namespace Fleety.Domain.Geofences;

public static class GeofenceGeometry
{
    private const double Epsilon = 0.000000001;

    public static bool ContainsPoint(
        IReadOnlyList<GeofencePolygonVertex> vertices,
        double latitude,
        double longitude)
    {
        if (vertices.Count < Geofence.MinimumPolygonVertexCount)
        {
            return false;
        }

        var inside = false;
        var previous = vertices.Count - 1;
        for (var current = 0; current < vertices.Count; current++)
        {
            var currentVertex = vertices[current];
            var previousVertex = vertices[previous];

            if (IsPointOnSegment(
                longitude,
                latitude,
                previousVertex.Longitude,
                previousVertex.Latitude,
                currentVertex.Longitude,
                currentVertex.Latitude))
            {
                return true;
            }

            var intersects =
                currentVertex.Latitude > latitude != previousVertex.Latitude > latitude
                && longitude < (previousVertex.Longitude - currentVertex.Longitude)
                * (latitude - currentVertex.Latitude)
                / (previousVertex.Latitude - currentVertex.Latitude)
                + currentVertex.Longitude;
            if (intersects)
            {
                inside = !inside;
            }

            previous = current;
        }

        return inside;
    }

    public static bool HasSelfIntersections(IReadOnlyList<GeofencePolygonVertex> vertices)
    {
        for (var first = 0; first < vertices.Count; first++)
        {
            var firstNext = (first + 1) % vertices.Count;
            for (var second = first + 1; second < vertices.Count; second++)
            {
                var secondNext = (second + 1) % vertices.Count;
                if (first == second
                    || first == secondNext
                    || firstNext == second
                    || firstNext == secondNext)
                {
                    continue;
                }

                if (SegmentsIntersect(
                    vertices[first].Longitude,
                    vertices[first].Latitude,
                    vertices[firstNext].Longitude,
                    vertices[firstNext].Latitude,
                    vertices[second].Longitude,
                    vertices[second].Latitude,
                    vertices[secondNext].Longitude,
                    vertices[secondNext].Latitude))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool SegmentsIntersect(
        double ax,
        double ay,
        double bx,
        double by,
        double cx,
        double cy,
        double dx,
        double dy)
    {
        var o1 = Orientation(ax, ay, bx, by, cx, cy);
        var o2 = Orientation(ax, ay, bx, by, dx, dy);
        var o3 = Orientation(cx, cy, dx, dy, ax, ay);
        var o4 = Orientation(cx, cy, dx, dy, bx, by);

        if (o1 != o2 && o3 != o4)
        {
            return true;
        }

        return o1 == 0 && IsPointOnSegment(cx, cy, ax, ay, bx, by)
            || o2 == 0 && IsPointOnSegment(dx, dy, ax, ay, bx, by)
            || o3 == 0 && IsPointOnSegment(ax, ay, cx, cy, dx, dy)
            || o4 == 0 && IsPointOnSegment(bx, by, cx, cy, dx, dy);
    }

    private static int Orientation(
        double ax,
        double ay,
        double bx,
        double by,
        double cx,
        double cy)
    {
        var value = (by - ay) * (cx - bx) - (bx - ax) * (cy - by);
        if (Math.Abs(value) < Epsilon)
        {
            return 0;
        }

        return value > 0 ? 1 : 2;
    }

    private static bool IsPointOnSegment(
        double pointX,
        double pointY,
        double startX,
        double startY,
        double endX,
        double endY)
    {
        var cross = (pointY - startY) * (endX - startX) - (pointX - startX) * (endY - startY);
        if (Math.Abs(cross) > Epsilon)
        {
            return false;
        }

        return pointX <= Math.Max(startX, endX) + Epsilon
            && pointX + Epsilon >= Math.Min(startX, endX)
            && pointY <= Math.Max(startY, endY) + Epsilon
            && pointY + Epsilon >= Math.Min(startY, endY);
    }
}
