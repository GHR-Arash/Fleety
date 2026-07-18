using Fleety.Application.LiveTracking;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Telemetry;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.LiveTracking;

public sealed class LiveTrackingRepository(FleetyDbContext dbContext) : ILiveTrackingRepository
{
    public async Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(
        LiveVehicleQuery query,
        CancellationToken cancellationToken)
    {
        var rows = (await BaseVehicleQuery(query.OrganizationId, query.EvaluatedAt)
            .ToArrayAsync(cancellationToken))
            .AsEnumerable();

        if (query.VehicleGroupId is not null)
        {
            rows = rows.Where(row => row.VehicleGroupId == query.VehicleGroupId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            rows = rows.Where(row => (row.LatestStatus ?? LatestVehicleStateStatuses.Unknown) == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(row =>
                row.PlateNumber.ToLower().Contains(search)
                || (row.DeviceExternalDeviceId != null && row.DeviceExternalDeviceId.ToLower().Contains(search))
                || (row.DriverDisplayName != null && row.DriverDisplayName.ToLower().Contains(search))
                || (row.Manufacturer != null && row.Manufacturer.ToLower().Contains(search))
                || (row.Model != null && row.Model.ToLower().Contains(search)));
        }

        return rows
            .Take(query.Limit)
            .ToArray();
    }

    public async Task<LiveVehicleReadModel?> GetVehicleAsync(
        Guid organizationId,
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var rows = await BaseVehicleQuery(organizationId, DateTimeOffset.UtcNow).ToArrayAsync(cancellationToken);
        return rows.SingleOrDefault(row => row.VehicleId == vehicleId);
    }

    public async Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(
        LiveVehicleTrailQuery query,
        CancellationToken cancellationToken)
    {
        var organizationId = new OrganizationId(query.OrganizationId);
        var vehicleId = new VehicleId(query.VehicleId);

        var telemetry = dbContext.TelemetryRecords
            .Where(record =>
                record.OrganizationId == organizationId
                && record.VehicleId == vehicleId);

        if (query.Since is not null)
        {
            telemetry = telemetry.Where(record => record.DeviceTimestamp >= query.Since.Value);
        }

        return await telemetry
            .OrderByDescending(record => record.DeviceTimestamp)
            .Take(query.Limit)
            .OrderBy(record => record.DeviceTimestamp)
            .Select(record => new LiveVehicleTrailPointDto(
                record.Id.Value,
                record.DeviceTimestamp,
                record.ReceivedAt,
                record.Latitude,
                record.Longitude,
                record.SpeedKph,
                record.HeadingDegrees,
                record.IgnitionOn))
            .ToArrayAsync(cancellationToken);
    }

    private IQueryable<LiveVehicleReadModel> BaseVehicleQuery(Guid organizationIdValue, DateTimeOffset evaluatedAt)
    {
        var organizationId = new OrganizationId(organizationIdValue);

        return
            from vehicle in dbContext.Vehicles
            where vehicle.OrganizationId == organizationId
                  && vehicle.Status == VehicleStatuses.Active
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
            join activeDeviceAssignment in dbContext.DeviceAssignments.Where(assignment => assignment.EndedAt == null)
                on new { vehicle.OrganizationId, vehicle.Id }
                equals new { activeDeviceAssignment.OrganizationId, Id = activeDeviceAssignment.VehicleId }
                into deviceAssignments
            from activeDeviceAssignment in deviceAssignments.DefaultIfEmpty()
            join device in dbContext.TrackingDevices
                on new { activeDeviceAssignment.OrganizationId, activeDeviceAssignment.TrackingDeviceId }
                equals new { device.OrganizationId, TrackingDeviceId = device.Id }
                into devices
            from device in devices.DefaultIfEmpty()
            let nextMaintenanceScheduledAt = dbContext.MaintenanceRecords
                .Where(record =>
                    record.OrganizationId == vehicle.OrganizationId
                    && record.VehicleId == vehicle.Id
                    && record.Status == MaintenanceRecordStatuses.Scheduled
                    && record.ScheduledAt <= evaluatedAt)
                .OrderBy(record => record.ScheduledAt)
                .Select(record => (DateTimeOffset?)record.ScheduledAt)
                .FirstOrDefault()
            orderby vehicle.PlateNumber
            select new LiveVehicleReadModel(
                vehicle.Id.Value,
                vehicle.OrganizationId.Value,
                vehicle.VehicleGroupId.Value,
                vehicle.PlateNumber,
                vehicle.Vin,
                vehicle.Manufacturer,
                vehicle.Model,
                vehicle.ProductionYear,
                vehicle.Type,
                vehicle.FuelType,
                vehicle.Odometer,
                vehicle.EngineHours,
                vehicle.Capacity,
                latestState == null ? null : latestState.Status,
                latestState == null ? null : latestState.Latitude,
                latestState == null ? null : latestState.Longitude,
                latestState == null ? null : latestState.SpeedKph,
                latestState == null ? null : latestState.HeadingDegrees,
                latestState == null ? null : latestState.IgnitionOn,
                latestState == null ? null : latestState.DeviceTimestamp,
                latestState == null ? null : latestState.ReceivedAt,
                latestState == null ? null : latestState.UpdatedAt,
                latestState != null && latestState.IsStale,
                driver == null ? null : driver.Id.Value,
                driver == null ? null : driver.DisplayName,
                device == null ? null : device.Id.Value,
                device == null ? null : device.ExternalDeviceId,
                device == null ? null : device.Protocol,
                nextMaintenanceScheduledAt != null,
                nextMaintenanceScheduledAt);
    }
}
