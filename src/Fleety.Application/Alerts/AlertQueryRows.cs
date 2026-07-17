namespace Fleety.Application.Alerts;

public sealed record AlertListQuery(
    Guid OrganizationId,
    string? Status,
    Guid? VehicleGroupId,
    Guid? VehicleId,
    string? SourceType,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record AlertReadModel(
    Guid AlertId,
    Guid OrganizationId,
    Guid VehicleId,
    Guid VehicleGroupId,
    string PlateNumber,
    Guid? GeofenceId,
    string? GeofenceName,
    string? GeofenceCategory,
    string SourceType,
    Guid SourceEventId,
    Guid? AlertRuleId,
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
    IReadOnlyCollection<AlertNoteReadModel> Notes);

public sealed record AlertNoteReadModel(
    Guid Id,
    Guid AuthorUserId,
    string Body,
    DateTimeOffset CreatedAt);
