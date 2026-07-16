using Fleety.Application.Geofences;
using Fleety.Domain.Geofences;
using Fleety.Domain.Telemetry;

namespace Fleety.Processing.Geofences;

public sealed class GeofenceProcessor(
    IGeofenceProcessingRepository geofences,
    GeofenceProcessingOptions options)
    : IGeofenceProcessor
{
    public async Task<IReadOnlyCollection<GeofenceEvent>> ApplyTelemetryAsync(
        TelemetryRecord telemetryRecord,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);

        var activeGeofences = await geofences.ListActiveForVehicleAsync(
            telemetryRecord.OrganizationId,
            telemetryRecord.VehicleId,
            cancellationToken);
        if (activeGeofences.Count == 0)
        {
            return [];
        }

        var hasChanges = false;
        var createdEvents = new List<GeofenceEvent>();
        foreach (var geofence in activeGeofences)
        {
            var isInside = IsInside(telemetryRecord, geofence);
            var state = await geofences.GetStateAsync(
                telemetryRecord.OrganizationId,
                telemetryRecord.VehicleId,
                geofence.GeofenceId,
                cancellationToken);

            if (state is null)
            {
                await geofences.AddStateAsync(
                    new GeofenceVehicleState(
                        telemetryRecord.OrganizationId,
                        telemetryRecord.VehicleId,
                        geofence.GeofenceId,
                        telemetryRecord.Id,
                        telemetryRecord.DeviceTimestamp,
                        isInside),
                    cancellationToken);
                hasChanges = true;
                continue;
            }

            if (telemetryRecord.DeviceTimestamp <= state.LastTelemetryAt)
            {
                continue;
            }

            var wasInside = state.IsInside;
            if (!state.ApplyTelemetry(telemetryRecord.Id, telemetryRecord.DeviceTimestamp, isInside))
            {
                continue;
            }

            hasChanges = true;
            if (wasInside == isInside)
            {
                continue;
            }

            if (!state.IsPendingTransitionReady(
                telemetryRecord.DeviceTimestamp,
                options.TransitionDebounceWindow))
            {
                continue;
            }

            if (!state.ConfirmPendingTransition())
            {
                continue;
            }

            var geofenceEvent = new GeofenceEvent(
                GeofenceEventId.New(),
                telemetryRecord.OrganizationId,
                telemetryRecord.VehicleId,
                geofence.GeofenceId,
                telemetryRecord.Id,
                isInside ? GeofenceEventTypes.Entered : GeofenceEventTypes.Exited,
                telemetryRecord.DeviceTimestamp,
                telemetryRecord.Latitude,
                telemetryRecord.Longitude);
            await geofences.AddEventAsync(
                geofenceEvent,
                cancellationToken);
            createdEvents.Add(geofenceEvent);
        }

        if (hasChanges)
        {
            await geofences.SaveChangesAsync(cancellationToken);
        }

        return createdEvents;
    }

    private static bool IsInside(TelemetryRecord telemetryRecord, ActiveGeofenceForProcessing geofence)
    {
        if (geofence.ShapeType == GeofenceShapeTypes.Polygon)
        {
            var vertices = geofence.PolygonVertices
                .OrderBy(vertex => vertex.Sequence)
                .Select(vertex => new GeofencePolygonVertex(
                    geofence.GeofenceId,
                    vertex.Sequence,
                    vertex.Latitude,
                    vertex.Longitude))
                .ToArray();

            return GeofenceGeometry.ContainsPoint(
                vertices,
                telemetryRecord.Latitude,
                telemetryRecord.Longitude);
        }

        if (geofence.CenterLatitude is null
            || geofence.CenterLongitude is null
            || geofence.RadiusMeters is null)
        {
            return false;
        }

        var distanceMeters = CalculateDistanceMeters(
            telemetryRecord.Latitude,
            telemetryRecord.Longitude,
            geofence.CenterLatitude.Value,
            geofence.CenterLongitude.Value);

        return distanceMeters <= geofence.RadiusMeters.Value;
    }

    private static double CalculateDistanceMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusMeters = 6_371_000;
        var dLat = ToRadians(latitude2 - latitude1);
        var dLon = ToRadians(longitude2 - longitude1);
        var lat1 = ToRadians(latitude1);
        var lat2 = ToRadians(latitude2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusMeters * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
