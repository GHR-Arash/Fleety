using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Geofences;

public sealed class GeofenceEventHistoryRepository(FleetyDbContext dbContext)
    : IGeofenceEventHistoryRepository
{
    public async Task<IReadOnlyCollection<GeofenceEventHistoryReadModel>> ListAsync(
        GeofenceEventHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);

        var rows =
            from geofenceEvent in dbContext.GeofenceEvents
            where geofenceEvent.OrganizationId == organizationId
            join vehicle in dbContext.Vehicles
                on new { geofenceEvent.OrganizationId, geofenceEvent.VehicleId }
                equals new { vehicle.OrganizationId, VehicleId = vehicle.Id }
            join geofence in dbContext.Geofences
                on new { geofenceEvent.OrganizationId, geofenceEvent.GeofenceId }
                equals new { geofence.OrganizationId, GeofenceId = geofence.Id }
            select new
            {
                Event = geofenceEvent,
                Vehicle = vehicle,
                Geofence = geofence
            };

        if (query.VehicleId is not null)
        {
            rows = rows.Where(row => row.Event.VehicleId == new VehicleId(query.VehicleId.Value));
        }

        if (query.VehicleGroupId is not null)
        {
            rows = rows.Where(row => row.Vehicle.VehicleGroupId == new VehicleGroupId(query.VehicleGroupId.Value));
        }

        if (query.VehicleGroupIds.Count > 0)
        {
            var vehicleGroupIds = query.VehicleGroupIds
                .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
                .ToArray();
            rows = rows.Where(row => vehicleGroupIds.Contains(row.Vehicle.VehicleGroupId));
        }

        if (query.GeofenceId is not null)
        {
            rows = rows.Where(row => row.Event.GeofenceId == new GeofenceId(query.GeofenceId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.EventType))
        {
            rows = rows.Where(row => row.Event.EventType == query.EventType);
        }

        if (!IsSqlite())
        {
            if (query.From is not null)
            {
                rows = rows.Where(row => row.Event.OccurredAt >= query.From.Value);
            }

            if (query.To is not null)
            {
                rows = rows.Where(row => row.Event.OccurredAt <= query.To.Value);
            }

            return await rows
                .OrderByDescending(row => row.Event.OccurredAt)
                .ThenBy(row => row.Event.Id)
                .Take(query.Limit)
                .Select(row => new GeofenceEventHistoryReadModel(
                    row.Event.Id.Value,
                    row.Event.OrganizationId.Value,
                    row.Event.VehicleId.Value,
                    row.Vehicle.VehicleGroupId.Value,
                    row.Vehicle.PlateNumber,
                    row.Event.GeofenceId.Value,
                    row.Geofence.Name,
                    row.Geofence.Category,
                    row.Event.EventType,
                    row.Event.OccurredAt,
                    row.Event.SourceTelemetryRecordId.Value,
                    row.Event.Latitude,
                    row.Event.Longitude))
                .ToArrayAsync(cancellationToken);
        }

        var projectedRows = await rows
            .Select(row => new GeofenceEventHistoryReadModel(
                row.Event.Id.Value,
                row.Event.OrganizationId.Value,
                row.Event.VehicleId.Value,
                row.Vehicle.VehicleGroupId.Value,
                row.Vehicle.PlateNumber,
                row.Event.GeofenceId.Value,
                row.Geofence.Name,
                row.Geofence.Category,
                row.Event.EventType,
                row.Event.OccurredAt,
                row.Event.SourceTelemetryRecordId.Value,
                row.Event.Latitude,
                row.Event.Longitude))
            .ToArrayAsync(cancellationToken);

        return projectedRows
            .Where(row => query.From is null || row.OccurredAt >= query.From.Value)
            .Where(row => query.To is null || row.OccurredAt <= query.To.Value)
            .OrderByDescending(row => row.OccurredAt)
            .ThenBy(row => row.EventId)
            .Take(query.Limit)
            .ToArray();
    }

    private bool IsSqlite()
    {
        return dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;
    }
}
