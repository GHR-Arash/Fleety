using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Geofences;

public sealed class Geofence
{
    public const int NameMaxLength = 120;
    public const int CategoryMaxLength = 80;
    public const double MinimumRadiusMeters = 1;
    public const int MinimumPolygonVertexCount = 3;
    public const int MaximumPolygonVertexCount = 100;

    private readonly List<GeofenceVehicleGroupAssignment> vehicleGroupAssignments = [];
    private readonly List<GeofencePolygonVertex> polygonVertices = [];

    private Geofence()
    {
    }

    public Geofence(
        GeofenceId id,
        OrganizationId organizationId,
        string name,
        string category,
        double centerLatitude,
        double centerLongitude,
        double radiusMeters,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        Id = id;
        OrganizationId = organizationId;
        ShapeType = GeofenceShapeTypes.Circle;
        Status = GeofenceStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateDetails(name, category, centerLatitude, centerLongitude, radiusMeters, vehicleGroupIds);

        UpdatedAt = CreatedAt;
    }

    public static Geofence CreatePolygon(
        GeofenceId id,
        OrganizationId organizationId,
        string name,
        string category,
        IReadOnlyCollection<GeofencePolygonCoordinate> vertices,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        var geofence = new Geofence
        {
            Id = id,
            OrganizationId = organizationId,
            ShapeType = GeofenceShapeTypes.Polygon,
            Status = GeofenceStatuses.Active,
            CreatedAt = DateTimeOffset.UtcNow
        };
        geofence.UpdatedAt = geofence.CreatedAt;
        geofence.UpdatePolygonDetails(name, category, vertices, vehicleGroupIds);
        geofence.UpdatedAt = geofence.CreatedAt;
        return geofence;
    }

    public GeofenceId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Category { get; private set; } = string.Empty;

    public string ShapeType { get; private set; } = GeofenceShapeTypes.Circle;

    public double? CenterLatitude { get; private set; }

    public double? CenterLongitude { get; private set; }

    public double? RadiusMeters { get; private set; }

    public string Status { get; private set; } = GeofenceStatuses.Active;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == GeofenceStatuses.Archived;

    public IReadOnlyCollection<GeofenceVehicleGroupAssignment> VehicleGroupAssignments =>
        vehicleGroupAssignments.AsReadOnly();

    public IReadOnlyCollection<GeofencePolygonVertex> PolygonVertices =>
        polygonVertices.AsReadOnly();

    public void UpdateDetails(
        string name,
        string category,
        double centerLatitude,
        double centerLongitude,
        double radiusMeters,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived geofences cannot be updated.");
        }

        Name = TrimRequired(name, NameMaxLength, nameof(name));
        Category = TrimRequired(category, CategoryMaxLength, nameof(category));
        ShapeType = GeofenceShapeTypes.Circle;
        CenterLatitude = ValidateLatitude(centerLatitude);
        CenterLongitude = ValidateLongitude(centerLongitude);
        RadiusMeters = ValidateRadius(radiusMeters);
        polygonVertices.Clear();
        ReplaceVehicleGroups(vehicleGroupIds);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdatePolygonDetails(
        string name,
        string category,
        IReadOnlyCollection<GeofencePolygonCoordinate> vertices,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived geofences cannot be updated.");
        }

        Name = TrimRequired(name, NameMaxLength, nameof(name));
        Category = TrimRequired(category, CategoryMaxLength, nameof(category));
        ShapeType = GeofenceShapeTypes.Polygon;
        CenterLatitude = null;
        CenterLongitude = null;
        RadiusMeters = null;
        ReplacePolygonVertices(vertices);
        ReplaceVehicleGroups(vehicleGroupIds);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(string status)
    {
        if (!GeofenceStatuses.IsSupported(status))
        {
            throw new ArgumentException("Geofence status is not supported.", nameof(status));
        }

        if (status == GeofenceStatuses.Archived)
        {
            Archive();
            return;
        }

        if (IsArchived)
        {
            throw new InvalidOperationException("Archived geofences cannot change status.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = GeofenceStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private void ReplaceVehicleGroups(IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (vehicleGroupIds.Count == 0)
        {
            throw new ArgumentException("At least one vehicle group is required.", nameof(vehicleGroupIds));
        }

        var uniqueVehicleGroupIds = vehicleGroupIds
            .Distinct()
            .ToArray();

        vehicleGroupAssignments.Clear();
        vehicleGroupAssignments.AddRange(
            uniqueVehicleGroupIds.Select(vehicleGroupId => new GeofenceVehicleGroupAssignment(Id, vehicleGroupId)));
    }

    private void ReplacePolygonVertices(IReadOnlyCollection<GeofencePolygonCoordinate> vertices)
    {
        if (vertices.Count is < MinimumPolygonVertexCount or > MaximumPolygonVertexCount)
        {
            throw new ArgumentException(
                $"Polygon geofences require between {MinimumPolygonVertexCount} and {MaximumPolygonVertexCount} vertices.",
                nameof(vertices));
        }

        var normalized = vertices
            .Select((vertex, index) => new GeofencePolygonVertex(
                Id,
                index,
                ValidateLatitude(vertex.Latitude),
                ValidateLongitude(vertex.Longitude)))
            .ToArray();

        for (var index = 0; index < normalized.Length; index++)
        {
            var current = normalized[index];
            var next = normalized[(index + 1) % normalized.Length];
            if (AreSameCoordinate(current, next))
            {
                throw new ArgumentException("Polygon vertices must not contain duplicate consecutive coordinates.", nameof(vertices));
            }
        }

        if (normalized.DistinctBy(vertex => (vertex.Latitude, vertex.Longitude)).Count() < MinimumPolygonVertexCount)
        {
            throw new ArgumentException("Polygon geofences require at least three distinct vertices.", nameof(vertices));
        }

        if (GeofenceGeometry.HasSelfIntersections(normalized))
        {
            throw new ArgumentException("Polygon geofence vertices must not self-intersect.", nameof(vertices));
        }

        polygonVertices.Clear();
        polygonVertices.AddRange(normalized);
    }

    private static bool AreSameCoordinate(GeofencePolygonVertex left, GeofencePolygonVertex right) =>
        left.Latitude == right.Latitude && left.Longitude == right.Longitude;

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
    }

    private static double ValidateLatitude(double value)
    {
        if (!double.IsFinite(value) || value is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Latitude must be between -90 and 90.");
        }

        return value;
    }

    private static double ValidateLongitude(double value)
    {
        if (!double.IsFinite(value) || value is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Longitude must be between -180 and 180.");
        }

        return value;
    }

    private static double ValidateRadius(double value)
    {
        if (!double.IsFinite(value) || value < MinimumRadiusMeters)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Radius must be at least 1 meter.");
        }

        return value;
    }
}

public readonly record struct GeofencePolygonCoordinate(double Latitude, double Longitude);
