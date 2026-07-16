namespace Fleety.Application.Geofences;

public sealed record GeofenceEventHistoryRequest(
    Guid? VehicleId,
    Guid? VehicleGroupId,
    Guid? GeofenceId,
    string? EventType,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit);

public sealed record GeofenceEventHistoryDto(
    Guid EventId,
    Guid OrganizationId,
    GeofenceEventVehicleDto Vehicle,
    GeofenceEventGeofenceDto Geofence,
    string EventType,
    DateTimeOffset OccurredAt,
    Guid SourceTelemetryRecordId,
    double Latitude,
    double Longitude);

public sealed record GeofenceEventVehicleDto(
    Guid Id,
    Guid VehicleGroupId,
    string PlateNumber);

public sealed record GeofenceEventGeofenceDto(
    Guid Id,
    string Name,
    string Category);

public sealed record GeofenceEventCsvExportResult(string FileName, string Content);
