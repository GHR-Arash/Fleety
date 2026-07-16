namespace Fleety.Application.Trips;

public sealed record TripHistoryListRequest(
    Guid? VehicleId,
    Guid? DriverId,
    Guid? VehicleGroupId,
    string? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit);

public sealed record TripVehicleSummaryDto(
    Guid Id,
    Guid VehicleGroupId,
    string PlateNumber);

public sealed record TripDriverSummaryDto(
    Guid Id,
    string DisplayName);

public sealed record TripSummaryDto(
    Guid TripId,
    Guid OrganizationId,
    TripVehicleSummaryDto Vehicle,
    TripDriverSummaryDto? Driver,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset LastTelemetryAt,
    double DistanceMeters,
    int RoutePointCount,
    double DurationSeconds);

public sealed record TripDetailDto(
    Guid TripId,
    Guid OrganizationId,
    TripVehicleSummaryDto Vehicle,
    TripDriverSummaryDto? Driver,
    string Status,
    Guid StartTelemetryRecordId,
    Guid? EndTelemetryRecordId,
    Guid LastTelemetryRecordId,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset LastTelemetryAt,
    double DistanceMeters,
    int RoutePointCount,
    double DurationSeconds);

public sealed record TripRoutePointDto(
    Guid RoutePointId,
    Guid SourceTelemetryRecordId,
    DateTimeOffset Timestamp,
    double Latitude,
    double Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    int Sequence);
