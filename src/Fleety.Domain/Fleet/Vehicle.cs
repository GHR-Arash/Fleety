using Fleety.Domain.Identity;

namespace Fleety.Domain.Fleet;

public sealed class Vehicle
{
    public const int PlateNumberMaxLength = 40;
    public const int VinMaxLength = 64;
    public const int ManufacturerMaxLength = 120;
    public const int ModelMaxLength = 120;
    public const int TypeMaxLength = 80;
    public const int FuelTypeMaxLength = 80;

    private Vehicle()
    {
    }

    public Vehicle(
        VehicleId id,
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        string plateNumber,
        string? vin = null,
        string? manufacturer = null,
        string? model = null,
        int? productionYear = null,
        string? type = null,
        string? fuelType = null,
        decimal? odometer = null,
        decimal? engineHours = null,
        int? capacity = null)
    {
        Id = id;
        OrganizationId = organizationId;
        VehicleGroupId = vehicleGroupId;
        Status = VehicleStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateDetails(
            vehicleGroupId,
            plateNumber,
            vin,
            manufacturer,
            model,
            productionYear,
            type,
            fuelType,
            odometer,
            engineHours,
            capacity);

        UpdatedAt = CreatedAt;
    }

    public VehicleId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }

    public string PlateNumber { get; private set; } = string.Empty;

    public string? Vin { get; private set; }

    public string? Manufacturer { get; private set; }

    public string? Model { get; private set; }

    public int? ProductionYear { get; private set; }

    public string? Type { get; private set; }

    public string? FuelType { get; private set; }

    public decimal? Odometer { get; private set; }

    public decimal? EngineHours { get; private set; }

    public int? Capacity { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == VehicleStatuses.Archived;

    public void UpdateDetails(
        VehicleGroupId vehicleGroupId,
        string plateNumber,
        string? vin = null,
        string? manufacturer = null,
        string? model = null,
        int? productionYear = null,
        string? type = null,
        string? fuelType = null,
        decimal? odometer = null,
        decimal? engineHours = null,
        int? capacity = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plateNumber);

        if (IsArchived)
        {
            throw new InvalidOperationException("Archived vehicles cannot be updated.");
        }

        PlateNumber = TrimRequired(plateNumber, PlateNumberMaxLength, nameof(plateNumber));
        VehicleGroupId = vehicleGroupId;
        Vin = TrimOptional(vin, VinMaxLength, nameof(vin));
        Manufacturer = TrimOptional(manufacturer, ManufacturerMaxLength, nameof(manufacturer));
        Model = TrimOptional(model, ModelMaxLength, nameof(model));
        ProductionYear = ValidateProductionYear(productionYear);
        Type = TrimOptional(type, TypeMaxLength, nameof(type));
        FuelType = TrimOptional(fuelType, FuelTypeMaxLength, nameof(fuelType));
        Odometer = ValidateNonNegative(odometer, nameof(odometer));
        EngineHours = ValidateNonNegative(engineHours, nameof(engineHours));
        Capacity = ValidateNonNegative(capacity, nameof(capacity));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = VehicleStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }

    private static string? TrimOptional(string? value, int maxLength, string parameterName)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: > 0 } && trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }

    private static int? ValidateProductionYear(int? year)
    {
        if (year is < 1886 or > 3000)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Production year is outside the supported range.");
        }

        return year;
    }

    private static decimal? ValidateNonNegative(decimal? value, string parameterName)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, $"{parameterName} cannot be negative.");
        }

        return value;
    }

    private static int? ValidateNonNegative(int? value, string parameterName)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, $"{parameterName} cannot be negative.");
        }

        return value;
    }
}
