namespace Fleety.Application.Trips;

public sealed record TripHistoryListQuery(
    Guid OrganizationId,
    Guid? VehicleId,
    Guid? DriverId,
    Guid? VehicleGroupId,
    string? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record TripHistoryReadModel(
    Guid TripId,
    Guid OrganizationId,
    Guid VehicleId,
    Guid VehicleGroupId,
    string PlateNumber,
    Guid? DriverId,
    string? DriverDisplayName,
    string Status,
    Guid StartTelemetryRecordId,
    Guid? EndTelemetryRecordId,
    Guid LastTelemetryRecordId,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset LastTelemetryAt,
    double DistanceMeters,
    int RoutePointCount);
