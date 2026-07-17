using Fleety.Application.Alerts;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Alerts;

public sealed class AlertReadRepository(FleetyDbContext dbContext) : IAlertReadRepository
{
    public async Task<IReadOnlyCollection<AlertReadModel>> ListAsync(
        AlertListQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);
        var rows =
            from alert in dbContext.Alerts.Include(alert => alert.Notes)
            where alert.OrganizationId == organizationId
            join vehicle in dbContext.Vehicles
                on new { alert.OrganizationId, alert.VehicleId }
                equals new { vehicle.OrganizationId, VehicleId = vehicle.Id }
            join geofence in dbContext.Geofences
                on new { alert.OrganizationId, GeofenceId = alert.GeofenceId }
                equals new { geofence.OrganizationId, GeofenceId = (GeofenceId?)geofence.Id }
                into geofenceRows
            from geofence in geofenceRows.DefaultIfEmpty()
            select new
            {
                Alert = alert,
                Vehicle = vehicle,
                Geofence = geofence
            };

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            rows = rows.Where(row => row.Alert.Status == query.Status);
        }

        if (query.VehicleGroupId is not null)
        {
            rows = rows.Where(row => row.Alert.VehicleGroupId == new VehicleGroupId(query.VehicleGroupId.Value));
        }

        if (query.VehicleGroupIds.Count > 0)
        {
            var vehicleGroupIds = query.VehicleGroupIds
                .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
                .ToArray();
            rows = rows.Where(row => vehicleGroupIds.Contains(row.Alert.VehicleGroupId));
        }

        if (query.VehicleId is not null)
        {
            rows = rows.Where(row => row.Alert.VehicleId == new VehicleId(query.VehicleId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.SourceType))
        {
            rows = rows.Where(row => row.Alert.SourceType == query.SourceType);
        }

        if (!IsSqlite())
        {
            if (query.From is not null)
            {
                rows = rows.Where(row => row.Alert.OccurredAt >= query.From.Value);
            }

            if (query.To is not null)
            {
                rows = rows.Where(row => row.Alert.OccurredAt <= query.To.Value);
            }

            var selectedRows = await rows
                .OrderByDescending(row => row.Alert.OccurredAt)
                .ThenBy(row => row.Alert.Id)
                .Take(query.Limit)
                .ToArrayAsync(cancellationToken);

            return selectedRows
                .Select(row => ToReadModel(row.Alert, row.Vehicle, row.Geofence))
                .ToArray();
        }

        var projectedRows = await rows
            .ToArrayAsync(cancellationToken);

        return projectedRows
            .Where(row => query.From is null || row.Alert.OccurredAt >= query.From.Value)
            .Where(row => query.To is null || row.Alert.OccurredAt <= query.To.Value)
            .OrderByDescending(row => row.Alert.OccurredAt)
            .ThenBy(row => row.Alert.Id)
            .Take(query.Limit)
            .Select(row => ToReadModel(row.Alert, row.Vehicle, row.Geofence))
            .ToArray();
    }

    public async Task<AlertReadModel?> GetAsync(
        Guid organizationId,
        Guid alertId,
        CancellationToken cancellationToken)
    {
        var orgId = new OrganizationId(organizationId);
        var rows =
            from alert in dbContext.Alerts.Include(alert => alert.Notes)
            where alert.OrganizationId == orgId
                && alert.Id == new AlertId(alertId)
            join vehicle in dbContext.Vehicles
                on new { alert.OrganizationId, alert.VehicleId }
                equals new { vehicle.OrganizationId, VehicleId = vehicle.Id }
            join geofence in dbContext.Geofences
                on new { alert.OrganizationId, GeofenceId = alert.GeofenceId }
                equals new { geofence.OrganizationId, GeofenceId = (GeofenceId?)geofence.Id }
                into geofenceRows
            from geofence in geofenceRows.DefaultIfEmpty()
            select new
            {
                Alert = alert,
                Vehicle = vehicle,
                Geofence = geofence
            };

        var row = await rows.SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ToReadModel(row.Alert, row.Vehicle, row.Geofence);
    }

    private static AlertReadModel ToReadModel(Alert alert, Vehicle vehicle, Geofence? geofence) =>
        new(
            alert.Id.Value,
            alert.OrganizationId.Value,
            alert.VehicleId.Value,
            alert.VehicleGroupId.Value,
            vehicle.PlateNumber,
            alert.GeofenceId?.Value,
            geofence?.Name,
            geofence?.Category,
            alert.SourceType,
            alert.SourceEventId,
            alert.AlertRuleId?.Value,
            alert.SourceTelemetryRecordId?.Value,
            alert.Title,
            alert.Severity,
            alert.Status,
            alert.OccurredAt,
            alert.Latitude,
            alert.Longitude,
            alert.CreatedAt,
            alert.UpdatedAt,
            alert.AcknowledgedAt,
            alert.AcknowledgedByUserId?.Value,
            alert.ResolvedAt,
            alert.ResolvedByUserId?.Value,
            alert.AssignedToUserId?.Value,
            alert.AssignedAt,
            alert.EscalationLevel,
            alert.EscalatedAt,
            alert.EscalatedByUserId?.Value,
            alert.Notes
                .OrderByDescending(note => note.CreatedAt)
                .Select(note => new AlertNoteReadModel(
                    note.Id.Value,
                    note.AuthorUserId.Value,
                    note.Body,
                    note.CreatedAt))
                .ToArray());

    private bool IsSqlite()
    {
        return dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;
    }

}
