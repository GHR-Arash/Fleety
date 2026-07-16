namespace Fleety.Application.Reports;

public sealed record VehicleActivityReportRequest(
    Guid? VehicleGroupId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit);

public sealed record VehicleActivityReportQuery(
    Guid OrganizationId,
    Guid? VehicleGroupId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record VehicleActivityReportRow(
    Guid VehicleId,
    Guid VehicleGroupId,
    string PlateNumber,
    Guid? ActiveDriverId,
    string? ActiveDriverName,
    string LatestStatus,
    DateTimeOffset? LastTelemetryAt,
    DateTimeOffset? LastReceivedAt,
    int TripCount,
    int CompletedTripCount,
    int ActiveTripCount,
    double DistanceMeters,
    double DurationSeconds,
    int RoutePointCount);

public sealed record VehicleActivityCsvExportResult(string FileName, string Content);
