using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Maintenance;

public sealed class MaintenanceRecord
{
    public const int StatusMaxLength = 40;
    public const int NotesMaxLength = 2000;
    public const decimal MaximumOdometerMeters = 1_000_000_000m;
    public const decimal MaximumEngineHours = 1_000_000m;
    public const decimal MaximumCostAmount = 1_000_000_000m;

    private MaintenanceRecord()
    {
    }

    public MaintenanceRecord(
        MaintenanceRecordId id,
        OrganizationId organizationId,
        MaintenancePlanId maintenancePlanId,
        VehicleId vehicleId,
        VehicleGroupId vehicleGroupId,
        DateTimeOffset scheduledAt,
        string? notes)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Maintenance record ID cannot be empty.", nameof(id));
        }

        Id = id;
        OrganizationId = organizationId;
        MaintenancePlanId = maintenancePlanId;
        VehicleId = vehicleId;
        VehicleGroupId = vehicleGroupId;
        ScheduledAt = scheduledAt;
        Notes = TrimOptional(notes, NotesMaxLength, nameof(notes));
        Status = MaintenanceRecordStatuses.Scheduled;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public MaintenanceRecordId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public MaintenancePlanId MaintenancePlanId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }

    public DateTimeOffset ScheduledAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public decimal? CompletedOdometerMeters { get; private set; }

    public decimal? CompletedEngineHours { get; private set; }

    public decimal? CostAmount { get; private set; }

    public string? Notes { get; private set; }

    public string Status { get; private set; } = MaintenanceRecordStatuses.Scheduled;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public bool IsCompleted => Status == MaintenanceRecordStatuses.Completed;

    /// <summary>
    /// Captures completion readings and closes the scheduled maintenance work.
    /// </summary>
    public void Complete(
        DateTimeOffset completedAt,
        decimal? completedOdometerMeters,
        decimal? completedEngineHours,
        decimal? costAmount,
        string? notes)
    {
        if (Status != MaintenanceRecordStatuses.Scheduled)
        {
            throw new InvalidOperationException("Only scheduled maintenance records can be completed.");
        }

        if (completedAt == default)
        {
            throw new ArgumentException("Completed timestamp is required.", nameof(completedAt));
        }

        var validatedOdometer = ValidateNonNegative(
            completedOdometerMeters,
            MaximumOdometerMeters,
            nameof(completedOdometerMeters));
        var validatedEngineHours = ValidateNonNegative(
            completedEngineHours,
            MaximumEngineHours,
            nameof(completedEngineHours));
        var validatedCost = ValidateNonNegative(costAmount, MaximumCostAmount, nameof(costAmount));
        var validatedNotes = TrimOptional(notes, NotesMaxLength, nameof(notes));

        CompletedAt = completedAt;
        CompletedOdometerMeters = validatedOdometer;
        CompletedEngineHours = validatedEngineHours;
        CostAmount = validatedCost;
        Notes = validatedNotes;
        Status = MaintenanceRecordStatuses.Completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Cancels scheduled maintenance without deleting the operational history.
    /// </summary>
    public void Cancel(string? notes)
    {
        if (Status != MaintenanceRecordStatuses.Scheduled)
        {
            throw new InvalidOperationException("Only scheduled maintenance records can be cancelled.");
        }

        Notes = TrimOptional(notes, NotesMaxLength, nameof(notes)) ?? Notes;
        Status = MaintenanceRecordStatuses.Cancelled;
        CancelledAt = DateTimeOffset.UtcNow;
        UpdatedAt = CancelledAt.Value;
    }

    private static decimal? ValidateNonNegative(decimal? value, decimal maximum, string parameterName)
    {
        if (value is < 0 || value > maximum)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"{parameterName} must be non-negative and at most {maximum}.");
        }

        return value;
    }

    private static string? TrimOptional(string? value, int maxLength, string parameterName)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: > 0 } && trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
    }
}
