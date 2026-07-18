using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Maintenance;

public sealed class MaintenancePlan
{
    public const int NameMaxLength = 160;
    public const int DescriptionMaxLength = 1000;
    public const int StatusMaxLength = 40;
    public const int MaximumIntervalDays = 3650;
    public const decimal MaximumOdometerIntervalMeters = 100_000_000m;
    public const decimal MaximumEngineHoursInterval = 100_000m;

    private readonly List<MaintenancePlanVehicleGroupAssignment> vehicleGroupAssignments = [];

    private MaintenancePlan()
    {
    }

    public MaintenancePlan(
        MaintenancePlanId id,
        OrganizationId organizationId,
        string name,
        string? description,
        int? intervalDays,
        decimal? intervalOdometerMeters,
        decimal? intervalEngineHours,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Maintenance plan ID cannot be empty.", nameof(id));
        }

        Id = id;
        OrganizationId = organizationId;
        Status = MaintenancePlanStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateDetails(
            name,
            description,
            intervalDays,
            intervalOdometerMeters,
            intervalEngineHours,
            vehicleGroupIds);

        UpdatedAt = CreatedAt;
    }

    public MaintenancePlanId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public int? IntervalDays { get; private set; }

    public decimal? IntervalOdometerMeters { get; private set; }

    public decimal? IntervalEngineHours { get; private set; }

    public DateTimeOffset? NextDueAt { get; private set; }

    public decimal? NextDueOdometerMeters { get; private set; }

    public decimal? NextDueEngineHours { get; private set; }

    public string Status { get; private set; } = MaintenancePlanStatuses.Active;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == MaintenancePlanStatuses.Archived;

    public IReadOnlyCollection<MaintenancePlanVehicleGroupAssignment> VehicleGroupAssignments =>
        vehicleGroupAssignments.AsReadOnly();

    /// <summary>
    /// Replaces maintenance schedule details while preserving the plan identity and lifecycle.
    /// </summary>
    public void UpdateDetails(
        string name,
        string? description,
        int? intervalDays,
        decimal? intervalOdometerMeters,
        decimal? intervalEngineHours,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived maintenance plans cannot be updated.");
        }

        Name = TrimRequired(name, NameMaxLength, nameof(name));
        Description = TrimOptional(description, DescriptionMaxLength, nameof(description));
        IntervalDays = ValidateIntervalDays(intervalDays);
        IntervalOdometerMeters = ValidateOdometerInterval(intervalOdometerMeters);
        IntervalEngineHours = ValidateEngineHoursInterval(intervalEngineHours);
        ValidateHasAtLeastOneTrigger(IntervalDays, IntervalOdometerMeters, IntervalEngineHours);
        ReplaceVehicleGroups(vehicleGroupIds);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Changes the plan lifecycle state without altering schedule details.
    /// </summary>
    public void ChangeStatus(string status)
    {
        if (!MaintenancePlanStatuses.IsSupported(status))
        {
            throw new ArgumentException("Maintenance plan status is not supported.", nameof(status));
        }

        if (status == MaintenancePlanStatuses.Archived)
        {
            Archive();
            return;
        }

        if (IsArchived)
        {
            throw new InvalidOperationException("Archived maintenance plans cannot change status.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Advances due markers from a completed maintenance record using the plan intervals.
    /// </summary>
    public void AdvanceAfterCompletion(
        DateTimeOffset completedAt,
        decimal? completedOdometerMeters,
        decimal? completedEngineHours)
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived maintenance plans cannot advance intervals.");
        }

        if (IntervalDays is not null)
        {
            NextDueAt = completedAt.AddDays(IntervalDays.Value);
        }

        if (IntervalOdometerMeters is not null && completedOdometerMeters is not null)
        {
            NextDueOdometerMeters = completedOdometerMeters.Value + IntervalOdometerMeters.Value;
        }

        if (IntervalEngineHours is not null && completedEngineHours is not null)
        {
            NextDueEngineHours = completedEngineHours.Value + IntervalEngineHours.Value;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Archives the plan so it is hidden from active management surfaces.
    /// </summary>
    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = MaintenancePlanStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private void ReplaceVehicleGroups(IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (vehicleGroupIds.Count == 0)
        {
            throw new ArgumentException("At least one vehicle group is required.", nameof(vehicleGroupIds));
        }

        vehicleGroupAssignments.Clear();
        vehicleGroupAssignments.AddRange(vehicleGroupIds
            .Distinct()
            .Select(vehicleGroupId => new MaintenancePlanVehicleGroupAssignment(Id, vehicleGroupId)));
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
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

    private static int? ValidateIntervalDays(int? value)
    {
        if (value is <= 0 or > MaximumIntervalDays)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Interval days must be greater than 0 and at most {MaximumIntervalDays}.");
        }

        return value;
    }

    private static decimal? ValidateOdometerInterval(decimal? value)
    {
        if (value is <= 0 or > MaximumOdometerIntervalMeters)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Odometer interval must be greater than 0 and at most {MaximumOdometerIntervalMeters} meters.");
        }

        return value;
    }

    private static decimal? ValidateEngineHoursInterval(decimal? value)
    {
        if (value is <= 0 or > MaximumEngineHoursInterval)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Engine-hours interval must be greater than 0 and at most {MaximumEngineHoursInterval}.");
        }

        return value;
    }

    private static void ValidateHasAtLeastOneTrigger(
        int? intervalDays,
        decimal? intervalOdometerMeters,
        decimal? intervalEngineHours)
    {
        if (intervalDays is null && intervalOdometerMeters is null && intervalEngineHours is null)
        {
            throw new ArgumentException("At least one maintenance trigger is required.");
        }
    }
}
