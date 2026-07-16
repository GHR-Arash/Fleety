namespace Fleety.Application.Geofences;

public sealed record GeofenceDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string Category,
    string ShapeType,
    double? CenterLatitude,
    double? CenterLongitude,
    double? RadiusMeters,
    IReadOnlyCollection<GeofencePolygonVertexDto> PolygonVertices,
    string Status,
    IReadOnlyCollection<Guid> VehicleGroupIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ArchivedAt);

public sealed record GeofencePolygonVertexDto(
    int Sequence,
    double Latitude,
    double Longitude);

public sealed record CreateGeofenceRequest(
    string Name,
    string Category,
    double CenterLatitude,
    double CenterLongitude,
    double RadiusMeters,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record CreatePolygonGeofenceRequest(
    string Name,
    string Category,
    IReadOnlyCollection<GeofencePolygonVertexDto> Vertices,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record UpdateGeofenceRequest(
    Guid GeofenceId,
    string Name,
    string Category,
    double CenterLatitude,
    double CenterLongitude,
    double RadiusMeters,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record UpdatePolygonGeofenceRequest(
    Guid GeofenceId,
    string Name,
    string Category,
    IReadOnlyCollection<GeofencePolygonVertexDto> Vertices,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record ChangeGeofenceStatusRequest(
    Guid GeofenceId,
    string Status);
