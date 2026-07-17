namespace Fleety.Application.Alerts;

public sealed record AlertListRequest(
    string? Status,
    Guid? VehicleGroupId,
    Guid? VehicleId,
    string? SourceType,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit);

public sealed record AlertDto(
    Guid AlertId,
    Guid OrganizationId,
    AlertVehicleDto Vehicle,
    AlertGeofenceDto? Geofence,
    string SourceType,
    Guid SourceEventId,
    Guid? SourceTelemetryRecordId,
    string Title,
    string Severity,
    string Status,
    DateTimeOffset OccurredAt,
    double? Latitude,
    double? Longitude,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? AcknowledgedAt,
    Guid? AcknowledgedByUserId,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedByUserId,
    Guid? AssignedToUserId,
    DateTimeOffset? AssignedAt,
    int EscalationLevel,
    DateTimeOffset? EscalatedAt,
    Guid? EscalatedByUserId,
    IReadOnlyCollection<AlertNoteDto> Notes,
    Guid? AlertRuleId = null);

public sealed record AlertNoteDto(
    Guid Id,
    Guid AuthorUserId,
    string Body,
    DateTimeOffset CreatedAt);

public sealed record AlertVehicleDto(
    Guid Id,
    Guid VehicleGroupId,
    string PlateNumber);

public sealed record AlertGeofenceDto(
    Guid Id,
    string Name,
    string Category);
