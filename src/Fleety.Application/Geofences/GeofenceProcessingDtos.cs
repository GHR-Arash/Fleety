using Fleety.Domain.Geofences;

namespace Fleety.Application.Geofences;

public sealed record ActiveGeofenceForProcessing(
    GeofenceId GeofenceId,
    string ShapeType,
    double? CenterLatitude,
    double? CenterLongitude,
    double? RadiusMeters,
    IReadOnlyCollection<ActiveGeofencePolygonVertex> PolygonVertices);

public sealed record ActiveGeofencePolygonVertex(
    int Sequence,
    double Latitude,
    double Longitude);
