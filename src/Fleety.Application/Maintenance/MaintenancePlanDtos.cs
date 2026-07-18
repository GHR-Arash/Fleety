namespace Fleety.Application.Maintenance;

public sealed record MaintenancePlanDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string? Description,
    int? IntervalDays,
    decimal? IntervalOdometerMeters,
    decimal? IntervalEngineHours,
    DateTimeOffset? NextDueAt,
    decimal? NextDueOdometerMeters,
    decimal? NextDueEngineHours,
    string Status,
    IReadOnlyCollection<Guid> VehicleGroupIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ArchivedAt);

public sealed record CreateMaintenancePlanRequest(
    string Name,
    string? Description,
    int? IntervalDays,
    decimal? IntervalOdometerMeters,
    decimal? IntervalEngineHours,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record UpdateMaintenancePlanRequest(
    Guid MaintenancePlanId,
    string Name,
    string? Description,
    int? IntervalDays,
    decimal? IntervalOdometerMeters,
    decimal? IntervalEngineHours,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record ChangeMaintenancePlanStatusRequest(
    Guid MaintenancePlanId,
    string Status);
