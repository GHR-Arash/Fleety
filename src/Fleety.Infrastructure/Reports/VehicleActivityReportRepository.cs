using Fleety.Application.Reports;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Reports;

public sealed class VehicleActivityReportRepository(FleetyDbContext dbContext) : IVehicleActivityReportRepository
{
    public async Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
        VehicleActivityReportQuery query,
        CancellationToken cancellationToken)
    {
        var vehicles = await ListVehicleRowsAsync(query, cancellationToken);
        if (vehicles.Count == 0)
        {
            return [];
        }

        var vehicleIds = vehicles.Select(vehicle => vehicle.VehicleId).ToHashSet();
        var tripRows = await ListTripRowsAsync(query, vehicleIds, cancellationToken);
        var tripsByVehicle = tripRows
            .GroupBy(trip => trip.VehicleId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        return vehicles
            .Select(vehicle =>
            {
                tripsByVehicle.TryGetValue(vehicle.VehicleId, out var trips);
                return ToReportRow(vehicle, trips ?? [], query.From, query.To);
            })
            .ToArray();
    }

    private async Task<IReadOnlyCollection<VehicleBaseRow>> ListVehicleRowsAsync(
        VehicleActivityReportQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);

        var vehicles = dbContext.Vehicles
            .Where(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Status == VehicleStatuses.Active);

        if (query.VehicleGroupId is not null)
        {
            vehicles = vehicles.Where(vehicle => vehicle.VehicleGroupId == new VehicleGroupId(query.VehicleGroupId.Value));
        }

        if (query.VehicleGroupIds.Count > 0)
        {
            var vehicleGroupIds = query.VehicleGroupIds
                .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
                .ToArray();
            vehicles = vehicles.Where(vehicle => vehicleGroupIds.Contains(vehicle.VehicleGroupId));
        }

        var rows =
            from vehicle in vehicles
            join latestState in dbContext.LatestVehicleStates
                on new { vehicle.OrganizationId, vehicle.Id }
                equals new { latestState.OrganizationId, Id = latestState.VehicleId }
                into latestStates
            from latestState in latestStates.DefaultIfEmpty()
            join activeDriverAssignment in dbContext.DriverAssignments.Where(assignment => assignment.EndedAt == null)
                on new { vehicle.OrganizationId, vehicle.Id }
                equals new { activeDriverAssignment.OrganizationId, Id = activeDriverAssignment.VehicleId }
                into driverAssignments
            from activeDriverAssignment in driverAssignments.DefaultIfEmpty()
            join driver in dbContext.Drivers
                on new { activeDriverAssignment.OrganizationId, activeDriverAssignment.DriverId }
                equals new { driver.OrganizationId, DriverId = driver.Id }
                into drivers
            from driver in drivers.DefaultIfEmpty()
            orderby vehicle.PlateNumber
            select new VehicleBaseRow(
                vehicle.Id.Value,
                vehicle.VehicleGroupId.Value,
                vehicle.PlateNumber,
                driver == null ? null : driver.Id.Value,
                driver == null ? null : driver.DisplayName,
                latestState == null ? LatestVehicleStateStatuses.Unknown : latestState.Status,
                latestState == null ? null : latestState.DeviceTimestamp,
                latestState == null ? null : latestState.ReceivedAt);

        return await rows
            .Take(query.Limit)
            .ToArrayAsync(cancellationToken);
    }

    private async Task<IReadOnlyCollection<TripAggregateSourceRow>> ListTripRowsAsync(
        VehicleActivityReportQuery query,
        IReadOnlySet<Guid> vehicleIds,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);

        var scopedVehicleIds = vehicleIds
            .Select(vehicleId => new VehicleId(vehicleId))
            .ToArray();

        var rows = dbContext.Trips
            .Where(trip => trip.OrganizationId == organizationId)
            .Where(trip => scopedVehicleIds.Contains(trip.VehicleId));

        var scopedRows = await rows
            .Select(trip => new TripAggregateQueryRow(
                trip.Id.Value,
                trip.VehicleId.Value,
                trip.Status,
                trip.StartedAt,
                trip.EndedAt,
                trip.LastTelemetryAt,
                trip.DistanceMeters,
                trip.RoutePointCount))
            .ToArrayAsync(cancellationToken);

        var filteredRows = scopedRows
            .Where(trip => query.From is null || (trip.EndedAt ?? trip.LastTelemetryAt) >= query.From.Value)
            .Where(trip => query.To is null || trip.StartedAt <= query.To.Value)
            .Select(trip => new TripAggregateSourceRow(
                trip.TripId,
                trip.VehicleId,
                trip.Status,
                trip.StartedAt,
                trip.EndedAt,
                trip.LastTelemetryAt,
                trip.DistanceMeters,
                trip.RoutePointCount,
                []))
            .ToArray();

        if ((query.From is null && query.To is null) || filteredRows.Length == 0)
        {
            return filteredRows;
        }

        var tripIds = filteredRows
            .Select(trip => new TripId(trip.TripId))
            .ToArray();
        var routePoints = await dbContext.TripRoutePoints
            .Where(point => tripIds.Contains(point.TripId))
            .Select(point => new RoutePointSourceRow(
                point.TripId.Value,
                point.Timestamp,
                point.Latitude,
                point.Longitude,
                point.Sequence))
            .ToArrayAsync(cancellationToken);
        var routePointsByTrip = routePoints
            .GroupBy(point => point.TripId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(point => point.Sequence)
                    .ToArray());

        return filteredRows
            .Select(trip =>
            {
                routePointsByTrip.TryGetValue(trip.TripId, out var points);
                return trip with { RoutePoints = points ?? [] };
            })
            .ToArray();
    }

    private static VehicleActivityReportRow ToReportRow(
        VehicleBaseRow vehicle,
        IReadOnlyCollection<TripAggregateSourceRow> trips,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        return new VehicleActivityReportRow(
            vehicle.VehicleId,
            vehicle.VehicleGroupId,
            vehicle.PlateNumber,
            vehicle.ActiveDriverId,
            vehicle.ActiveDriverName,
            vehicle.LatestStatus,
            vehicle.LastTelemetryAt,
            vehicle.LastReceivedAt,
            trips.Count,
            trips.Count(trip => trip.Status == TripStatuses.Completed),
            trips.Count(trip => trip.Status == TripStatuses.Active),
            trips.Sum(trip => CalculateReportDistanceMeters(trip, from, to)),
            trips.Sum(trip => CalculateOverlappingDurationSeconds(trip, from, to)),
            trips.Sum(trip => trip.RoutePointCount));
    }

    private static double CalculateReportDistanceMeters(
        TripAggregateSourceRow trip,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        if (from is null && to is null)
        {
            return trip.DistanceMeters;
        }

        var inWindowPoints = trip.RoutePoints
            .Where(point => PointIsInsidePeriod(point, from, to))
            .ToArray();
        if (inWindowPoints.Length < 2)
        {
            return trip.DistanceMeters;
        }

        var distanceMeters = 0.0;
        for (var index = 1; index < inWindowPoints.Length; index++)
        {
            var previous = inWindowPoints[index - 1];
            var current = inWindowPoints[index];
            distanceMeters += CalculateDistanceMeters(
                previous.Latitude,
                previous.Longitude,
                current.Latitude,
                current.Longitude);
        }

        return distanceMeters;
    }

    private static bool PointIsInsidePeriod(
        RoutePointSourceRow point,
        DateTimeOffset? from,
        DateTimeOffset? to) =>
        (from is null || point.Timestamp >= from.Value)
        && (to is null || point.Timestamp <= to.Value);

    private static double CalculateOverlappingDurationSeconds(
        TripAggregateSourceRow trip,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        var start = from is not null && from.Value > trip.StartedAt ? from.Value : trip.StartedAt;
        var tripEnd = trip.EndedAt ?? trip.LastTelemetryAt;
        var end = to is not null && to.Value < tripEnd ? to.Value : tripEnd;
        var duration = end - start;

        return Math.Max(0, duration.TotalSeconds);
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

    private sealed record VehicleBaseRow(
        Guid VehicleId,
        Guid VehicleGroupId,
        string PlateNumber,
        Guid? ActiveDriverId,
        string? ActiveDriverName,
        string LatestStatus,
        DateTimeOffset? LastTelemetryAt,
        DateTimeOffset? LastReceivedAt);

    private sealed record TripAggregateSourceRow(
        Guid TripId,
        Guid VehicleId,
        string Status,
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt,
        DateTimeOffset LastTelemetryAt,
        double DistanceMeters,
        int RoutePointCount,
        IReadOnlyCollection<RoutePointSourceRow> RoutePoints);

    private sealed record TripAggregateQueryRow(
        Guid TripId,
        Guid VehicleId,
        string Status,
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt,
        DateTimeOffset LastTelemetryAt,
        double DistanceMeters,
        int RoutePointCount);

    private sealed record RoutePointSourceRow(
        Guid TripId,
        DateTimeOffset Timestamp,
        double Latitude,
        double Longitude,
        int Sequence);
}
