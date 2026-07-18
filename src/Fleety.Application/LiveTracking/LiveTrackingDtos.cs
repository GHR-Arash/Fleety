namespace Fleety.Application.LiveTracking;

public sealed record LiveTrackingListRequest(
    string? Status,
    Guid? VehicleGroupId,
    string? Search,
    int? Limit);

public sealed record LiveTrackingTrailRequest(
    int? Limit,
    DateTimeOffset? Since);

public sealed record LiveDriverSummaryDto(
    Guid Id,
    string DisplayName);

public sealed record LiveDeviceSummaryDto(
    Guid Id,
    string ExternalDeviceId,
    string Protocol);

public sealed record LiveVehicleSummaryDto(
    Guid VehicleId,
    Guid OrganizationId,
    Guid VehicleGroupId,
    string PlateNumber,
    string? Manufacturer,
    string? Model,
    string Status,
    double? Latitude,
    double? Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    bool? IgnitionOn,
    DateTimeOffset? DeviceTimestamp,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? UpdatedAt,
    bool IsStale,
    LiveDriverSummaryDto? Driver,
    LiveDeviceSummaryDto? Device,
    bool IsUnderMaintenance = false,
    DateTimeOffset? NextMaintenanceScheduledAt = null);

public sealed record LiveVehicleDetailDto(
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
    string Status,
    double? Latitude,
    double? Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    bool? IgnitionOn,
    DateTimeOffset? DeviceTimestamp,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? UpdatedAt,
    bool IsStale,
    LiveDriverSummaryDto? Driver,
    LiveDeviceSummaryDto? Device,
    bool IsUnderMaintenance = false,
    DateTimeOffset? NextMaintenanceScheduledAt = null);

public sealed record LiveVehicleTrailPointDto(
    Guid TelemetryRecordId,
    DateTimeOffset DeviceTimestamp,
    DateTimeOffset ReceivedAt,
    double Latitude,
    double Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    bool? IgnitionOn);
