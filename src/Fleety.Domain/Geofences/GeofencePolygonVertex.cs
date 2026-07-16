namespace Fleety.Domain.Geofences;

public sealed class GeofencePolygonVertex
{
    private GeofencePolygonVertex()
    {
    }

    public GeofencePolygonVertex(
        GeofenceId geofenceId,
        int sequence,
        double latitude,
        double longitude)
    {
        GeofenceId = geofenceId;
        Sequence = sequence;
        Latitude = latitude;
        Longitude = longitude;
    }

    public GeofenceId GeofenceId { get; private set; }

    public int Sequence { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }
}
