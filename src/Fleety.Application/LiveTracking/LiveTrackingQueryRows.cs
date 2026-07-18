namespace Fleety.Application.LiveTracking;

public sealed record LiveVehicleQuery(
    Guid OrganizationId,
    Guid? VehicleGroupId,
    string? Status,
    string? Search,
    int Limit,
    DateTimeOffset EvaluatedAt);

public sealed record LiveVehicleTrailQuery(
    Guid OrganizationId,
    Guid VehicleId,
    int Limit,
    DateTimeOffset? Since);

public sealed record LiveVehicleReadModel(
    Guid VehicleId,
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
    string? LatestStatus,
    double? Latitude,
    double? Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    bool? IgnitionOn,
    DateTimeOffset? DeviceTimestamp,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? UpdatedAt,
    bool IsStale,
    Guid? DriverId,
    string? DriverDisplayName,
    Guid? DeviceId,
    string? DeviceExternalDeviceId,
    string? DeviceProtocol,
    bool IsUnderMaintenance = false,
    DateTimeOffset? NextMaintenanceScheduledAt = null);
