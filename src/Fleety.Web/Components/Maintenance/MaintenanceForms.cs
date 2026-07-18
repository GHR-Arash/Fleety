using System.ComponentModel.DataAnnotations;
using Fleety.Domain.Maintenance;

namespace Fleety.Web.Components.Maintenance;

public sealed class MaintenancePlanForm : IValidatableObject
{
    [Required]
    [StringLength(MaintenancePlan.NameMaxLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(MaintenancePlan.DescriptionMaxLength)]
    public string? Description { get; set; }

    [Range(1, MaintenancePlan.MaximumIntervalDays)]
    public int? IntervalDays { get; set; }

    [Range(typeof(decimal), "0.01", "100000000")]
    public decimal? IntervalOdometerMeters { get; set; }

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal? IntervalEngineHours { get; set; }

    public HashSet<Guid> VehicleGroupIds { get; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IntervalDays is null && IntervalOdometerMeters is null && IntervalEngineHours is null)
        {
            yield return new ValidationResult("At least one maintenance trigger is required.");
        }

        if (VehicleGroupIds.Count == 0)
        {
            yield return new ValidationResult("At least one vehicle group is required.");
        }
    }
}

public sealed class MaintenanceRecordForm
{
    [Required]
    public Guid? MaintenancePlanId { get; set; }

    [Required]
    public Guid? VehicleId { get; set; }

    [Required]
    public DateTime? ScheduledDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(MaintenanceRecord.NotesMaxLength)]
    public string? Notes { get; set; }
}

public sealed class MaintenanceCompletionForm
{
    [Required]
    public DateTime? CompletedDate { get; set; } = DateTime.UtcNow.Date;

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal? CompletedOdometerMeters { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? CompletedEngineHours { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal? CostAmount { get; set; }

    [StringLength(MaintenanceRecord.NotesMaxLength)]
    public string? Notes { get; set; }
}

public readonly record struct VehicleGroupToggle(Guid VehicleGroupId, bool IsSelected);
