using Fleety.Application.Authorization;
using Fleety.Application.Common;

namespace Fleety.Application.Trips;

public sealed class TripHistoryService(
    ICurrentOrganizationContext currentOrganization,
    ITripHistoryRepository trips)
{
    private const int DefaultLimit = 100;
    private const int MaxLimit = 500;

    public async Task<IReadOnlyCollection<TripSummaryDto>> ListAsync(
        TripHistoryListRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessRequestedVehicleGroup(request.VehicleGroupId))
        {
            return [];
        }

        var rows = await trips.ListAsync(
            new TripHistoryListQuery(
                currentOrganization.OrganizationId.Value,
                request.VehicleId,
                request.DriverId,
                request.VehicleGroupId,
                NormalizeStatus(request.Status),
                request.From,
                request.To,
                NormalizeLimit(request.Limit),
                currentOrganization.VehicleGroupIds),
            cancellationToken);

        return rows
            .Select(ToSummaryDto)
            .ToArray();
    }

    public async Task<ApplicationResult<TripDetailDto>> GetAsync(
        Guid tripId,
        CancellationToken cancellationToken = default)
    {
        var row = await trips.GetAsync(
            currentOrganization.OrganizationId.Value,
            tripId,
            cancellationToken);

        if (row is null || !CanAccessVehicleGroup(row.VehicleGroupId))
        {
            return ApplicationResult<TripDetailDto>.Failure(ApplicationError.NotFound("Trip was not found."));
        }

        return ApplicationResult<TripDetailDto>.Success(ToDetailDto(row));
    }

    public async Task<ApplicationResult<IReadOnlyCollection<TripRoutePointDto>>> ListRouteAsync(
        Guid tripId,
        CancellationToken cancellationToken = default)
    {
        var detail = await GetAsync(tripId, cancellationToken);
        if (!detail.IsSuccess)
        {
            return ApplicationResult<IReadOnlyCollection<TripRoutePointDto>>.Failure(detail.Error!);
        }

        var route = await trips.ListRouteAsync(
            currentOrganization.OrganizationId.Value,
            tripId,
            cancellationToken);

        return ApplicationResult<IReadOnlyCollection<TripRoutePointDto>>.Success(route);
    }

    private bool CanAccessRequestedVehicleGroup(Guid? vehicleGroupId)
    {
        return vehicleGroupId is null || CanAccessVehicleGroup(vehicleGroupId.Value);
    }

    private bool CanAccessVehicleGroup(Guid vehicleGroupId)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId);
    }

    private static string? NormalizeStatus(string? status)
    {
        return string.IsNullOrWhiteSpace(status) ? null : status.Trim();
    }

    private static int NormalizeLimit(int? limit)
    {
        return Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
    }

    private static TripSummaryDto ToSummaryDto(TripHistoryReadModel row)
    {
        return new TripSummaryDto(
            row.TripId,
            row.OrganizationId,
            new TripVehicleSummaryDto(row.VehicleId, row.VehicleGroupId, row.PlateNumber),
            ToDriverDto(row),
            row.Status,
            row.StartedAt,
            row.EndedAt,
            row.LastTelemetryAt,
            row.DistanceMeters,
            row.RoutePointCount,
            CalculateDurationSeconds(row));
    }

    private static TripDetailDto ToDetailDto(TripHistoryReadModel row)
    {
        return new TripDetailDto(
            row.TripId,
            row.OrganizationId,
            new TripVehicleSummaryDto(row.VehicleId, row.VehicleGroupId, row.PlateNumber),
            ToDriverDto(row),
            row.Status,
            row.StartTelemetryRecordId,
            row.EndTelemetryRecordId,
            row.LastTelemetryRecordId,
            row.StartedAt,
            row.EndedAt,
            row.LastTelemetryAt,
            row.DistanceMeters,
            row.RoutePointCount,
            CalculateDurationSeconds(row));
    }

    private static TripDriverSummaryDto? ToDriverDto(TripHistoryReadModel row)
    {
        return row.DriverId is null || row.DriverDisplayName is null
            ? null
            : new TripDriverSummaryDto(row.DriverId.Value, row.DriverDisplayName);
    }

    private static double CalculateDurationSeconds(TripHistoryReadModel row)
    {
        var duration = (row.EndedAt ?? row.LastTelemetryAt) - row.StartedAt;
        return Math.Max(0, duration.TotalSeconds);
    }
}
