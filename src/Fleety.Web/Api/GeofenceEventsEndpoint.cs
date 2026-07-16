using System.Text;
using Fleety.Application.Geofences;

namespace Fleety.Web.Api;

public static class GeofenceEventsEndpoint
{
    public static IEndpointRouteBuilder MapGeofenceEventsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/geofence-events")
            .RequireAuthorization();

        group.MapGet("/", async (
            Guid? vehicleId,
            Guid? vehicleGroupId,
            Guid? geofenceId,
            string? eventType,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            GeofenceEventHistoryService history,
            CancellationToken cancellationToken) =>
        {
            var results = await history.ListAsync(
                new GeofenceEventHistoryRequest(vehicleId, vehicleGroupId, geofenceId, eventType, from, to, limit),
                cancellationToken);

            return Results.Ok(results);
        });

        group.MapGet("/export.csv", async (
            Guid? vehicleId,
            Guid? vehicleGroupId,
            Guid? geofenceId,
            string? eventType,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            GeofenceEventCsvExportService exporter,
            CancellationToken cancellationToken) =>
        {
            var result = await exporter.ExportAsync(
                new GeofenceEventHistoryRequest(vehicleId, vehicleGroupId, geofenceId, eventType, from, to, limit),
                cancellationToken);

            return Results.File(
                Encoding.UTF8.GetBytes(result.Content),
                GeofenceEventCsvExportService.ContentType,
                result.FileName);
        });

        return endpoints;
    }
}
