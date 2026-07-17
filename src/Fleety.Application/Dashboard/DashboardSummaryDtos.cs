namespace Fleety.Application.Dashboard;

public sealed record DashboardSummaryRequest(
    Guid? VehicleGroupId,
    DateTimeOffset? From,
    DateTimeOffset? To);

public sealed record DashboardSummaryQuery(
    Guid OrganizationId,
    Guid? VehicleGroupId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    DateTimeOffset EvaluatedAt,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record DashboardSummaryDto(
    DateTimeOffset From,
    DateTimeOffset To,
    IReadOnlyCollection<DashboardMetricDto> Metrics,
    IReadOnlyCollection<DashboardStatusCountDto> FleetStatus,
    DashboardTripSummaryDto Trips,
    DashboardAlertSummaryDto Alerts,
    DashboardMaintenanceSummaryDto Maintenance);

public sealed record DashboardMetricDto(
    string Key,
    string Label,
    decimal Value,
    string Unit,
    string LinkHref);

public sealed record DashboardStatusCountDto(
    string Status,
    int Count,
    string LinkHref);

public sealed record DashboardTripSummaryDto(
    int ActiveTrips,
    int CompletedTrips,
    double DistanceMeters,
    double UtilizationPercent,
    string LinkHref);

public sealed record DashboardAlertSummaryDto(
    int OpenAlerts,
    int AcknowledgedAlerts,
    int EscalatedAlerts,
    string LinkHref);

public sealed record DashboardMaintenanceSummaryDto(
    int DueCount,
    int UnavailableVehicleCount,
    string LinkHref);
