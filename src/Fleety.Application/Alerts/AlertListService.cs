using Fleety.Application.Authorization;
using Fleety.Domain.Alerts;

namespace Fleety.Application.Alerts;

public sealed class AlertListService(
    ICurrentOrganizationContext currentOrganization,
    IAlertReadRepository repository)
{
    private const int DefaultLimit = 100;
    private const int MaxLimit = 500;

    public async Task<IReadOnlyCollection<AlertDto>> ListAsync(
        AlertListRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessRequestedVehicleGroup(request.VehicleGroupId))
        {
            return [];
        }

        var status = NormalizeStatus(request.Status);
        if (status == UnsupportedStatus.Marker)
        {
            return [];
        }

        var sourceType = NormalizeSourceType(request.SourceType);
        if (sourceType == UnsupportedSourceType.Marker)
        {
            return [];
        }

        var rows = await repository.ListAsync(
            new AlertListQuery(
                currentOrganization.OrganizationId.Value,
                status.Value,
                request.VehicleGroupId,
                request.VehicleId,
                sourceType.Value,
                request.From,
                request.To,
                NormalizeLimit(request.Limit),
                currentOrganization.VehicleGroupIds),
            cancellationToken);

        return rows.Select(ToDto).ToArray();
    }

    private bool CanAccessRequestedVehicleGroup(Guid? vehicleGroupId)
    {
        return vehicleGroupId is null
            || currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);
    }

    internal static AlertDto ToDto(AlertReadModel row) =>
        new(
            row.AlertId,
            row.OrganizationId,
            new AlertVehicleDto(row.VehicleId, row.VehicleGroupId, row.PlateNumber),
            row.GeofenceId is null
                ? null
                : new AlertGeofenceDto(
                    row.GeofenceId.Value,
                    row.GeofenceName ?? "Unknown geofence",
                    row.GeofenceCategory ?? "Unknown"),
            row.SourceType,
            row.SourceEventId,
            row.SourceTelemetryRecordId,
            row.Title,
            row.Severity,
            row.Status,
            row.OccurredAt,
            row.Latitude,
            row.Longitude,
            row.CreatedAt,
            row.UpdatedAt,
            row.AcknowledgedAt,
            row.AcknowledgedByUserId,
            row.ResolvedAt,
            row.ResolvedByUserId,
            row.AssignedToUserId,
            row.AssignedAt,
            row.EscalationLevel,
            row.EscalatedAt,
            row.EscalatedByUserId,
            row.Notes
                .OrderByDescending(note => note.CreatedAt)
                .Select(note => new AlertNoteDto(note.Id, note.AuthorUserId, note.Body, note.CreatedAt))
                .ToArray(),
            row.AlertRuleId);

    private static StatusFilter NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return new StatusFilter(null);
        }

        var normalized = status.Trim();
        return AlertStatuses.IsSupported(normalized)
            ? new StatusFilter(normalized)
            : UnsupportedStatus.Marker;
    }

    private static SourceTypeFilter NormalizeSourceType(string? sourceType)
    {
        if (string.IsNullOrWhiteSpace(sourceType))
        {
            return new SourceTypeFilter(null);
        }

        var normalized = sourceType.Trim();
        return AlertSourceTypes.IsSupported(normalized)
            ? new SourceTypeFilter(normalized)
            : UnsupportedSourceType.Marker;
    }

    private static int NormalizeLimit(int? limit)
    {
        return Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
    }

    private sealed record StatusFilter(string? Value);

    private sealed record SourceTypeFilter(string? Value);

    private static class UnsupportedStatus
    {
        public static readonly StatusFilter Marker = new("__unsupported__");
    }

    private static class UnsupportedSourceType
    {
        public static readonly SourceTypeFilter Marker = new("__unsupported__");
    }
}
