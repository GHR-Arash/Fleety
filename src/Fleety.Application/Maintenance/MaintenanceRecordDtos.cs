namespace Fleety.Application.Maintenance;

public sealed record MaintenanceRecordDto(
    Guid Id,
    Guid OrganizationId,
    Guid MaintenancePlanId,
    Guid VehicleId,
    Guid VehicleGroupId,
    DateTimeOffset ScheduledAt,
    DateTimeOffset? CompletedAt,
    decimal? CompletedOdometerMeters,
    decimal? CompletedEngineHours,
    decimal? CostAmount,
    string? Notes,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CancelledAt);

public sealed record CreateMaintenanceRecordRequest(
    Guid MaintenancePlanId,
    Guid VehicleId,
    DateTimeOffset ScheduledAt,
    string? Notes);

public sealed record CompleteMaintenanceRecordRequest(
    Guid MaintenanceRecordId,
    DateTimeOffset CompletedAt,
    decimal? CompletedOdometerMeters,
    decimal? CompletedEngineHours,
    decimal? CostAmount,
    string? Notes);

public sealed record CancelMaintenanceRecordRequest(
    Guid MaintenanceRecordId,
    string? Notes);
