namespace Fleety.Application.Geofences;

public sealed record GeofenceEventHistoryQuery(
    Guid OrganizationId,
    Guid? VehicleId,
    Guid? VehicleGroupId,
    Guid? GeofenceId,
    string? EventType,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record GeofenceEventHistoryReadModel(
    Guid EventId,
    Guid OrganizationId,
    Guid VehicleId,
    Guid VehicleGroupId,
    string PlateNumber,
    Guid GeofenceId,
    string GeofenceName,
    string GeofenceCategory,
    string EventType,
    DateTimeOffset OccurredAt,
    Guid SourceTelemetryRecordId,
    double Latitude,
    double Longitude);
