using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Telemetry;

namespace Fleety.Application.LiveTracking;

public sealed class LiveTrackingService(
    ICurrentOrganizationContext currentOrganization,
    ILiveTrackingRepository repository)
{
    private const int DefaultListLimit = 500;
    private const int MaxListLimit = 1000;
    private const int DefaultTrailLimit = 100;
    private const int MaxTrailLimit = 500;

    public async Task<IReadOnlyCollection<LiveVehicleSummaryDto>> ListVehiclesAsync(
        LiveTrackingListRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = new LiveVehicleQuery(
            currentOrganization.OrganizationId.Value,
            request.VehicleGroupId,
            NormalizeStatus(request.Status),
            NormalizeSearch(request.Search),
            NormalizeLimit(request.Limit, DefaultListLimit, MaxListLimit),
            DateTimeOffset.UtcNow);

        var rows = await repository.ListVehiclesAsync(query, cancellationToken);

        return rows
            .Where(IsVehicleGroupAuthorized)
            .Select(ToSummaryDto)
            .ToArray();
    }

    public async Task<ApplicationResult<LiveVehicleDetailDto>> GetVehicleAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        var row = await repository.GetVehicleAsync(
            currentOrganization.OrganizationId.Value,
            vehicleId,
            cancellationToken);

        if (row is null || !IsVehicleGroupAuthorized(row))
        {
            return ApplicationResult<LiveVehicleDetailDto>.Failure(
                ApplicationError.NotFound("Live vehicle was not found."));
        }

        return ApplicationResult<LiveVehicleDetailDto>.Success(ToDetailDto(row));
    }

    public async Task<ApplicationResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>> ListTrailAsync(
        Guid vehicleId,
        LiveTrackingTrailRequest request,
        CancellationToken cancellationToken = default)
    {
        var row = await repository.GetVehicleAsync(
            currentOrganization.OrganizationId.Value,
            vehicleId,
            cancellationToken);

        if (row is null || !IsVehicleGroupAuthorized(row))
        {
            return ApplicationResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>.Failure(
                ApplicationError.NotFound("Live vehicle was not found."));
        }

        var query = new LiveVehicleTrailQuery(
            currentOrganization.OrganizationId.Value,
            vehicleId,
            NormalizeLimit(request.Limit, DefaultTrailLimit, MaxTrailLimit),
            request.Since);

        var trail = await repository.ListTrailAsync(query, cancellationToken);

        return ApplicationResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>.Success(trail);
    }

    private bool IsVehicleGroupAuthorized(LiveVehicleReadModel row)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(row.VehicleGroupId);
    }

    private static int NormalizeLimit(int? limit, int defaultLimit, int maxLimit)
    {
        if (limit is null or <= 0)
        {
            return defaultLimit;
        }

        return Math.Min(limit.Value, maxLimit);
    }

    private static string? NormalizeStatus(string? status)
    {
        return string.IsNullOrWhiteSpace(status) ? null : status.Trim();
    }

    private static string? NormalizeSearch(string? search)
    {
        return string.IsNullOrWhiteSpace(search) ? null : search.Trim();
    }

    private static LiveVehicleSummaryDto ToSummaryDto(LiveVehicleReadModel row) =>
        new(
            row.VehicleId,
            row.OrganizationId,
            row.VehicleGroupId,
            row.PlateNumber,
            row.Manufacturer,
            row.Model,
            row.LatestStatus ?? LatestVehicleStateStatuses.Unknown,
            row.Latitude,
            row.Longitude,
            row.SpeedKph,
            row.HeadingDegrees,
            row.IgnitionOn,
            row.DeviceTimestamp,
            row.ReceivedAt,
            row.UpdatedAt,
            row.IsStale,
            ToDriverDto(row),
            ToDeviceDto(row),
            row.IsUnderMaintenance,
            row.NextMaintenanceScheduledAt);

    private static LiveVehicleDetailDto ToDetailDto(LiveVehicleReadModel row) =>
        new(
            row.VehicleId,
            row.OrganizationId,
            row.VehicleGroupId,
            row.PlateNumber,
            row.Vin,
            row.Manufacturer,
            row.Model,
            row.ProductionYear,
            row.Type,
            row.FuelType,
            row.Odometer,
            row.EngineHours,
            row.Capacity,
            row.LatestStatus ?? LatestVehicleStateStatuses.Unknown,
            row.Latitude,
            row.Longitude,
            row.SpeedKph,
            row.HeadingDegrees,
            row.IgnitionOn,
            row.DeviceTimestamp,
            row.ReceivedAt,
            row.UpdatedAt,
            row.IsStale,
            ToDriverDto(row),
            ToDeviceDto(row),
            row.IsUnderMaintenance,
            row.NextMaintenanceScheduledAt);

    private static LiveDriverSummaryDto? ToDriverDto(LiveVehicleReadModel row)
    {
        return row.DriverId is null || row.DriverDisplayName is null
            ? null
            : new LiveDriverSummaryDto(row.DriverId.Value, row.DriverDisplayName);
    }

    private static LiveDeviceSummaryDto? ToDeviceDto(LiveVehicleReadModel row)
    {
        return row.DeviceId is null || row.DeviceExternalDeviceId is null || row.DeviceProtocol is null
            ? null
            : new LiveDeviceSummaryDto(row.DeviceId.Value, row.DeviceExternalDeviceId, row.DeviceProtocol);
    }
}
