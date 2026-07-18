using Fleety.Application.Dashboard;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Dashboard;

public sealed class DashboardSummaryRepository(FleetyDbContext dbContext) : IDashboardSummaryRepository
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(
        DashboardSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var vehicles = await ListVehicleRowsAsync(query, cancellationToken);
        var vehicleIds = vehicles.Select(vehicle => vehicle.VehicleId).ToHashSet();
        var trips = await ListTripRowsAsync(query, vehicleIds, cancellationToken);
        var alerts = await ListAlertRowsAsync(query, vehicleIds, cancellationToken);
        var vehicleGroupIds = vehicles.Select(vehicle => vehicle.VehicleGroupId).ToHashSet();
        var maintenanceDue = await CountDueMaintenanceRecordsAsync(query, vehicleGroupIds, cancellationToken);
        var unavailableVehicleCount = await CountUnavailableVehiclesAsync(query, vehicleIds, cancellationToken);
        var activeDriverCount = await CountActiveDriversAsync(query, vehicleIds, cancellationToken);

        var activeTrips = trips.Count(trip => trip.Status == TripStatuses.Active);
        var completedTrips = trips.Count(trip => trip.Status == TripStatuses.Completed);
        var distanceMeters = trips.Sum(trip => trip.DistanceMeters);
        var idleSeconds = CalculateCurrentIdleSeconds(vehicles, query.EvaluatedAt);
        var utilizationPercent = vehicles.Count == 0
            ? 0
            : Math.Round(activeTrips * 100d / vehicles.Count, 1);
        var openAlerts = alerts.Count(alert => alert.Status == AlertStatuses.Open);
        var acknowledgedAlerts = alerts.Count(alert => alert.Status == AlertStatuses.Acknowledged);
        var escalatedAlerts = alerts.Count(alert => alert.EscalationLevel > 0 && alert.Status != AlertStatuses.Resolved);

        return new DashboardSummaryDto(
            query.From ?? query.EvaluatedAt,
            query.To ?? query.EvaluatedAt,
            [
                new DashboardMetricDto("vehicles", "Vehicles", vehicles.Count, "count", LiveLink(query)),
                new DashboardMetricDto("activeTrips", "Active trips", activeTrips, "count", TripsLink(query)),
                new DashboardMetricDto("openAlerts", "Open alerts", openAlerts, "count", AlertsLink(query)),
                new DashboardMetricDto("distance", "Distance", (decimal)Math.Round(distanceMeters, 2), "meters", ReportsLink(query)),
                new DashboardMetricDto("idleTime", "Idle time", (decimal)Math.Round(idleSeconds, 2), "seconds", ReportsLink(query)),
                new DashboardMetricDto("utilization", "Utilization", (decimal)utilizationPercent, "percent", ReportsLink(query)),
                new DashboardMetricDto("activeDrivers", "Active drivers", activeDriverCount, "count", ReportsLink(query)),
                new DashboardMetricDto("maintenanceDue", "Maintenance due", maintenanceDue, "count", MaintenanceLink(query))
            ],
            BuildStatusCounts(vehicles),
            new DashboardTripSummaryDto(activeTrips, completedTrips, distanceMeters, utilizationPercent, TripsLink(query)),
            new DashboardAlertSummaryDto(openAlerts, acknowledgedAlerts, escalatedAlerts, AlertsLink(query)),
            new DashboardMaintenanceSummaryDto(maintenanceDue, unavailableVehicleCount, MaintenanceLink(query)));
    }

    private async Task<IReadOnlyCollection<DashboardVehicleRow>> ListVehicleRowsAsync(
        DashboardSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);
        var vehicles = dbContext.Vehicles
            .Where(vehicle => vehicle.OrganizationId == organizationId && vehicle.Status == VehicleStatuses.Active);

        if (query.VehicleGroupId is not null)
        {
            vehicles = vehicles.Where(vehicle => vehicle.VehicleGroupId == new VehicleGroupId(query.VehicleGroupId.Value));
        }

        if (query.VehicleGroupIds.Count > 0)
        {
            var vehicleGroupIds = query.VehicleGroupIds.Select(id => new VehicleGroupId(id)).ToArray();
            vehicles = vehicles.Where(vehicle => vehicleGroupIds.Contains(vehicle.VehicleGroupId));
        }

        var rows =
            from vehicle in vehicles
            join latestState in dbContext.LatestVehicleStates
                on new { vehicle.OrganizationId, vehicle.Id }
                equals new { latestState.OrganizationId, Id = latestState.VehicleId }
                into latestStates
            from latestState in latestStates.DefaultIfEmpty()
            select new DashboardVehicleRow(
                vehicle.Id.Value,
                vehicle.VehicleGroupId.Value,
                latestState == null ? LatestVehicleStateStatuses.Unknown : latestState.Status,
                latestState == null ? null : latestState.StatusChangedAt);

        return await rows.ToArrayAsync(cancellationToken);
    }

    private async Task<IReadOnlyCollection<DashboardTripRow>> ListTripRowsAsync(
        DashboardSummaryQuery query,
        IReadOnlySet<Guid> vehicleIds,
        CancellationToken cancellationToken)
    {
        if (vehicleIds.Count == 0)
        {
            return [];
        }

        var organizationId = new OrganizationId(query.OrganizationId);
        var scopedVehicleIds = vehicleIds.Select(id => new VehicleId(id)).ToArray();

        var rows = await dbContext.Trips
            .Where(trip => trip.OrganizationId == organizationId && scopedVehicleIds.Contains(trip.VehicleId))
            .Select(trip => new DashboardTripRow(
                trip.VehicleId.Value,
                trip.Status,
                trip.StartedAt,
                trip.EndedAt,
                trip.LastTelemetryAt,
                trip.DistanceMeters))
            .ToArrayAsync(cancellationToken);

        return rows
            .Where(trip => query.From is null || (trip.EndedAt ?? trip.LastTelemetryAt) >= query.From.Value)
            .Where(trip => query.To is null || trip.StartedAt <= query.To.Value)
            .ToArray();
    }

    private async Task<IReadOnlyCollection<DashboardAlertRow>> ListAlertRowsAsync(
        DashboardSummaryQuery query,
        IReadOnlySet<Guid> vehicleIds,
        CancellationToken cancellationToken)
    {
        if (vehicleIds.Count == 0)
        {
            return [];
        }

        var organizationId = new OrganizationId(query.OrganizationId);
        var scopedVehicleIds = vehicleIds.Select(id => new VehicleId(id)).ToArray();

        return await dbContext.Alerts
            .Where(alert => alert.OrganizationId == organizationId && scopedVehicleIds.Contains(alert.VehicleId))
            .Where(alert => alert.Status != AlertStatuses.Resolved)
            .Select(alert => new DashboardAlertRow(alert.Status, alert.EscalationLevel))
            .ToArrayAsync(cancellationToken);
    }

    private async Task<int> CountActiveDriversAsync(
        DashboardSummaryQuery query,
        IReadOnlySet<Guid> vehicleIds,
        CancellationToken cancellationToken)
    {
        if (vehicleIds.Count == 0)
        {
            return 0;
        }

        var organizationId = new OrganizationId(query.OrganizationId);
        var scopedVehicleIds = vehicleIds.Select(id => new VehicleId(id)).ToArray();

        return await dbContext.DriverAssignments
            .Where(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.EndedAt == null
                && scopedVehicleIds.Contains(assignment.VehicleId))
            .Select(assignment => assignment.DriverId)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    private async Task<int> CountDueMaintenanceRecordsAsync(
        DashboardSummaryQuery query,
        IReadOnlySet<Guid> vehicleGroupIds,
        CancellationToken cancellationToken)
    {
        if (vehicleGroupIds.Count == 0)
        {
            return 0;
        }

        var organizationId = new OrganizationId(query.OrganizationId);
        var records = await dbContext.MaintenanceRecords
            .Where(record =>
                record.OrganizationId == organizationId
                && record.Status == MaintenanceRecordStatuses.Scheduled)
            .Select(record => new DashboardMaintenanceRecordRow(
                record.VehicleGroupId.Value,
                record.ScheduledAt))
            .ToArrayAsync(cancellationToken);

        return records.Count(record =>
            record.ScheduledAt <= query.EvaluatedAt
            && vehicleGroupIds.Contains(record.VehicleGroupId));
    }

    private async Task<int> CountUnavailableVehiclesAsync(
        DashboardSummaryQuery query,
        IReadOnlySet<Guid> vehicleIds,
        CancellationToken cancellationToken)
    {
        if (vehicleIds.Count == 0)
        {
            return 0;
        }

        var organizationId = new OrganizationId(query.OrganizationId);
        var rows = await dbContext.MaintenanceRecords
            .Where(record =>
                record.OrganizationId == organizationId
                && record.Status == MaintenanceRecordStatuses.Scheduled)
            .Select(record => new DashboardMaintenanceVehicleRow(
                record.VehicleId.Value,
                record.ScheduledAt))
            .ToArrayAsync(cancellationToken);

        return rows
            .Where(record => record.ScheduledAt <= query.EvaluatedAt)
            .Select(record => record.VehicleId)
            .Where(vehicleIds.Contains)
            .Distinct()
            .Count();
    }

    private static IReadOnlyCollection<DashboardStatusCountDto> BuildStatusCounts(
        IReadOnlyCollection<DashboardVehicleRow> vehicles) =>
        vehicles
            .GroupBy(vehicle => vehicle.Status)
            .OrderBy(group => group.Key)
            .Select(group => new DashboardStatusCountDto(
                group.Key,
                group.Count(),
                $"/live?status={Uri.EscapeDataString(group.Key)}"))
            .ToArray();

    private static double CalculateCurrentIdleSeconds(
        IReadOnlyCollection<DashboardVehicleRow> vehicles,
        DateTimeOffset evaluatedAt) =>
        vehicles
            .Where(vehicle => vehicle.Status == LatestVehicleStateStatuses.Idle && vehicle.StatusChangedAt is not null)
            .Sum(vehicle => Math.Max(0, (evaluatedAt - vehicle.StatusChangedAt!.Value).TotalSeconds));

    private static string LiveLink(DashboardSummaryQuery query) =>
        query.VehicleGroupId is null ? "/live" : $"/live?vehicleGroupId={query.VehicleGroupId.Value:D}";

    private static string TripsLink(DashboardSummaryQuery query) =>
        WithPeriod("/trips", query);

    private static string AlertsLink(DashboardSummaryQuery query) =>
        query.VehicleGroupId is null
            ? "/alerts?status=open"
            : $"/alerts?status=open&vehicleGroupId={query.VehicleGroupId.Value:D}";

    private static string MaintenanceLink(DashboardSummaryQuery query) =>
        query.VehicleGroupId is null
            ? "/maintenance"
            : $"/maintenance?vehicleGroupId={query.VehicleGroupId.Value:D}";

    private static string ReportsLink(DashboardSummaryQuery query) =>
        WithPeriod("/reports", query);

    private static string WithPeriod(string path, DashboardSummaryQuery query)
    {
        var parts = new List<string>();
        if (query.VehicleGroupId is not null)
        {
            parts.Add($"vehicleGroupId={query.VehicleGroupId.Value:D}");
        }

        if (query.From is not null)
        {
            parts.Add($"from={Uri.EscapeDataString(query.From.Value.ToString("O"))}");
        }

        if (query.To is not null)
        {
            parts.Add($"to={Uri.EscapeDataString(query.To.Value.ToString("O"))}");
        }

        return parts.Count == 0 ? path : $"{path}?{string.Join("&", parts)}";
    }

    private sealed record DashboardVehicleRow(
        Guid VehicleId,
        Guid VehicleGroupId,
        string Status,
        DateTimeOffset? StatusChangedAt);

    private sealed record DashboardMaintenanceRecordRow(
        Guid VehicleGroupId,
        DateTimeOffset ScheduledAt);

    private sealed record DashboardMaintenanceVehicleRow(
        Guid VehicleId,
        DateTimeOffset ScheduledAt);

    private sealed record DashboardTripRow(
        Guid VehicleId,
        string Status,
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt,
        DateTimeOffset LastTelemetryAt,
        double DistanceMeters);

    private sealed record DashboardAlertRow(
        string Status,
        int EscalationLevel);
}
