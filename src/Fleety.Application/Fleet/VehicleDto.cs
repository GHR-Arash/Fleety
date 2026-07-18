namespace Fleety.Application.Fleet;

public sealed record VehicleDto(
    Guid Id,
    Guid OrganizationId,
    Guid VehicleGroupId,
    string PlateNumber,
    string? Vin,
    string? Manufacturer,
    string? Model,
    int? ProductionYear,
    string? Type,
    string? FuelType,
    decimal? Odometer,
    decimal? EngineHours,
    int? Capacity,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ArchivedAt,
    bool IsUnderMaintenance = false,
    DateTimeOffset? NextMaintenanceScheduledAt = null);
