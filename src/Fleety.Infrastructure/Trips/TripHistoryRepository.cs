using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Trips;

public sealed class TripHistoryRepository(FleetyDbContext dbContext) : ITripHistoryRepository
{
    public async Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
        TripHistoryListQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);

        var rows =
            from trip in dbContext.Trips
            where trip.OrganizationId == organizationId
            join vehicle in dbContext.Vehicles
                on new { trip.OrganizationId, trip.VehicleId }
                equals new { vehicle.OrganizationId, VehicleId = vehicle.Id }
            join driver in dbContext.Drivers
                on new { trip.OrganizationId, trip.DriverId }
                equals new { driver.OrganizationId, DriverId = (DriverId?)driver.Id }
                into drivers
            from driver in drivers.DefaultIfEmpty()
            select new
            {
                Trip = trip,
                Vehicle = vehicle,
                Driver = driver
            };

        if (query.VehicleId is not null)
        {
            rows = rows.Where(row => row.Trip.VehicleId == new VehicleId(query.VehicleId.Value));
        }

        if (query.DriverId is not null)
        {
            rows = rows.Where(row => row.Trip.DriverId == new DriverId(query.DriverId.Value));
        }

        if (query.VehicleGroupId is not null)
        {
            rows = rows.Where(row => row.Vehicle.VehicleGroupId == new VehicleGroupId(query.VehicleGroupId.Value));
        }

        if (query.VehicleGroupIds.Count > 0)
        {
            rows = rows.Where(row => query.VehicleGroupIds.Contains(row.Vehicle.VehicleGroupId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            rows = rows.Where(row => row.Trip.Status == query.Status);
        }

        if (query.From is not null)
        {
            rows = rows.Where(row => (row.Trip.EndedAt ?? row.Trip.LastTelemetryAt) >= query.From.Value);
        }

        if (query.To is not null)
        {
            rows = rows.Where(row => row.Trip.StartedAt <= query.To.Value);
        }

        return await rows
            .OrderByDescending(row => row.Trip.StartedAt)
            .Take(query.Limit)
            .Select(row => new TripHistoryReadModel(
                row.Trip.Id.Value,
                row.Trip.OrganizationId.Value,
                row.Trip.VehicleId.Value,
                row.Vehicle.VehicleGroupId.Value,
                row.Vehicle.PlateNumber,
                row.Driver == null ? null : row.Driver.Id.Value,
                row.Driver == null ? null : row.Driver.DisplayName,
                row.Trip.Status,
                row.Trip.StartTelemetryRecordId.Value,
                row.Trip.EndTelemetryRecordId.HasValue ? row.Trip.EndTelemetryRecordId.Value.Value : null,
                row.Trip.LastTelemetryRecordId.Value,
                row.Trip.StartedAt,
                row.Trip.EndedAt,
                row.Trip.LastTelemetryAt,
                row.Trip.DistanceMeters,
                row.Trip.RoutePointCount))
            .ToArrayAsync(cancellationToken);
    }

    public Task<TripHistoryReadModel?> GetAsync(
        Guid organizationId,
        Guid tripId,
        CancellationToken cancellationToken)
    {
        var organization = new OrganizationId(organizationId);
        var id = new TripId(tripId);

        return (
            from trip in dbContext.Trips
            where trip.OrganizationId == organization
                  && trip.Id == id
            join vehicle in dbContext.Vehicles
                on new { trip.OrganizationId, trip.VehicleId }
                equals new { vehicle.OrganizationId, VehicleId = vehicle.Id }
            join driver in dbContext.Drivers
                on new { trip.OrganizationId, trip.DriverId }
                equals new { driver.OrganizationId, DriverId = (DriverId?)driver.Id }
                into drivers
            from driver in drivers.DefaultIfEmpty()
            select new TripHistoryReadModel(
                trip.Id.Value,
                trip.OrganizationId.Value,
                trip.VehicleId.Value,
                vehicle.VehicleGroupId.Value,
                vehicle.PlateNumber,
                driver == null ? null : driver.Id.Value,
                driver == null ? null : driver.DisplayName,
                trip.Status,
                trip.StartTelemetryRecordId.Value,
                trip.EndTelemetryRecordId.HasValue ? trip.EndTelemetryRecordId.Value.Value : null,
                trip.LastTelemetryRecordId.Value,
                trip.StartedAt,
                trip.EndedAt,
                trip.LastTelemetryAt,
                trip.DistanceMeters,
                trip.RoutePointCount))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
        Guid organizationId,
        Guid tripId,
        CancellationToken cancellationToken)
    {
        var organization = new OrganizationId(organizationId);
        var id = new TripId(tripId);

        return await (
            from point in dbContext.TripRoutePoints
            join trip in dbContext.Trips
                on point.TripId equals trip.Id
            where trip.OrganizationId == organization
                  && trip.Id == id
            orderby point.Sequence
            select new TripRoutePointDto(
                point.Id.Value,
                point.SourceTelemetryRecordId.Value,
                point.Timestamp,
                point.Latitude,
                point.Longitude,
                point.SpeedKph,
                point.HeadingDegrees,
                point.Sequence))
            .ToArrayAsync(cancellationToken);
    }

}
