using Fleety.Application.Authorization;
using Fleety.Domain.Geofences;

namespace Fleety.Application.Geofences;

public sealed class GeofenceEventHistoryService(
    ICurrentOrganizationContext currentOrganization,
    IGeofenceEventHistoryRepository repository)
{
    private const int DefaultLimit = 100;
    private const int MaxLimit = 500;

    public async Task<IReadOnlyCollection<GeofenceEventHistoryDto>> ListAsync(
        GeofenceEventHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessRequestedVehicleGroup(request.VehicleGroupId))
        {
            return [];
        }

        var eventType = NormalizeEventType(request.EventType);
        if (eventType == UnsupportedEventType.Marker)
        {
            return [];
        }

        var rows = await repository.ListAsync(
            new GeofenceEventHistoryQuery(
                currentOrganization.OrganizationId.Value,
                request.VehicleId,
                request.VehicleGroupId,
                request.GeofenceId,
                eventType.Value,
                request.From,
                request.To,
                NormalizeLimit(request.Limit),
                currentOrganization.VehicleGroupIds),
            cancellationToken);

        return rows
            .Select(ToDto)
            .ToArray();
    }

    private bool CanAccessRequestedVehicleGroup(Guid? vehicleGroupId)
    {
        return vehicleGroupId is null
            || currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);
    }

    private static EventTypeFilter NormalizeEventType(string? eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return new EventTypeFilter(null);
        }

        var normalized = eventType.Trim();
        return GeofenceEventTypes.IsSupported(normalized)
            ? new EventTypeFilter(normalized)
            : UnsupportedEventType.Marker;
    }

    private static int NormalizeLimit(int? limit)
    {
        return Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
    }

    private static GeofenceEventHistoryDto ToDto(GeofenceEventHistoryReadModel row)
    {
        return new GeofenceEventHistoryDto(
            row.EventId,
            row.OrganizationId,
            new GeofenceEventVehicleDto(row.VehicleId, row.VehicleGroupId, row.PlateNumber),
            new GeofenceEventGeofenceDto(row.GeofenceId, row.GeofenceName, row.GeofenceCategory),
            row.EventType,
            row.OccurredAt,
            row.SourceTelemetryRecordId,
            row.Latitude,
            row.Longitude);
    }

    private sealed record EventTypeFilter(string? Value);

    private static class UnsupportedEventType
    {
        public static readonly EventTypeFilter Marker = new("__unsupported__");
    }
}
