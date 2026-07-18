using System.Globalization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Maintenance;

namespace Fleety.Web.Components.Maintenance;

public static class MaintenanceUiFormat
{
    public static string PlanIntervalSummary(MaintenancePlanDto plan)
    {
        var intervals = new List<string>();
        if (plan.IntervalDays is not null)
        {
            intervals.Add($"{plan.IntervalDays.Value} days");
        }

        if (plan.IntervalOdometerMeters is not null)
        {
            intervals.Add($"{plan.IntervalOdometerMeters.Value:0.#} m");
        }

        if (plan.IntervalEngineHours is not null)
        {
            intervals.Add($"{plan.IntervalEngineHours.Value:0.#} engine hours");
        }

        return intervals.Count == 0 ? "No triggers" : string.Join(", ", intervals);
    }

    public static string PlanDueSummary(MaintenancePlanDto plan)
    {
        var markers = new List<string>();
        if (plan.NextDueAt is not null)
        {
            markers.Add($"date {FormatDate(plan.NextDueAt.Value)}");
        }

        if (plan.NextDueOdometerMeters is not null)
        {
            markers.Add($"odometer {plan.NextDueOdometerMeters.Value:0.#} m");
        }

        if (plan.NextDueEngineHours is not null)
        {
            markers.Add($"engine {plan.NextDueEngineHours.Value:0.#} h");
        }

        return markers.Count == 0 ? "Next due not set" : $"Next due: {string.Join(", ", markers)}";
    }

    public static string PlanGroupSummary(
        MaintenancePlanDto plan,
        IReadOnlyCollection<VehicleGroupDto> vehicleGroups)
    {
        var names = plan.VehicleGroupIds
            .Select(vehicleGroupId => GroupName(vehicleGroupId, vehicleGroups))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToArray();

        return names.Length == 0 ? "No assigned groups" : $"Groups: {string.Join(", ", names)}";
    }

    public static string ReadingSummary(MaintenanceRecordDto record)
    {
        var parts = new List<string>();
        if (record.CompletedOdometerMeters is not null)
        {
            parts.Add($"{record.CompletedOdometerMeters.Value:0.#} m");
        }

        if (record.CompletedEngineHours is not null)
        {
            parts.Add($"{record.CompletedEngineHours.Value:0.#} h");
        }

        if (record.CostAmount is not null)
        {
            parts.Add(record.CostAmount.Value.ToString("C", CultureInfo.CurrentCulture));
        }

        return parts.Count == 0 ? "no readings" : string.Join(", ", parts);
    }

    public static string PlanName(Guid planId, IReadOnlyCollection<MaintenancePlanDto> plans) =>
        plans.FirstOrDefault(plan => plan.Id == planId)?.Name ?? "Unknown plan";

    public static string VehicleName(Guid vehicleId, IReadOnlyCollection<VehicleDto> vehicles) =>
        vehicles.FirstOrDefault(vehicle => vehicle.Id == vehicleId)?.PlateNumber ?? "Unknown vehicle";

    public static string GroupName(Guid vehicleGroupId, IReadOnlyCollection<VehicleGroupDto> vehicleGroups) =>
        vehicleGroups.FirstOrDefault(group => group.Id == vehicleGroupId)?.Name ?? "Unknown group";

    public static string FormatDate(DateTimeOffset value) =>
        value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    public static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(value.Date, TimeSpan.Zero);

    public static string StatusClass(string status) =>
        status is MaintenancePlanStatuses.Inactive or MaintenanceRecordStatuses.Cancelled
            ? "status-inactive"
            : string.Empty;
}
