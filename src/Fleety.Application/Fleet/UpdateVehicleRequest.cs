namespace Fleety.Application.Fleet;

public sealed record UpdateVehicleRequest(
    Guid VehicleId,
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
    int? Capacity);
