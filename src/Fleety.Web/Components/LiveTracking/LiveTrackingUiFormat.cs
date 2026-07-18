using Fleety.Application.LiveTracking;
using Fleety.Domain.Telemetry;

namespace Fleety.Web.Components.LiveTracking;

public static class LiveTrackingUiFormat
{
    public static IReadOnlyCollection<string> Statuses { get; } =
    [
        LatestVehicleStateStatuses.Moving,
        LatestVehicleStateStatuses.Idle,
        LatestVehicleStateStatuses.Stopped,
        LatestVehicleStateStatuses.Offline,
        LatestVehicleStateStatuses.Unknown
    ];

    public static string StatusClass(string? status) =>
        $"live-status-{(string.IsNullOrWhiteSpace(status) ? LatestVehicleStateStatuses.Unknown : status).Trim().ToLowerInvariant()}";

    public static string Coordinates(double? latitude, double? longitude)
    {
        return latitude is null || longitude is null
            ? "Location unavailable"
            : $"{latitude.Value:0.00000}, {longitude.Value:0.00000}";
    }

    public static string LastUpdate(DateTimeOffset? timestamp)
    {
        return timestamp is null
            ? "No telemetry"
            : timestamp.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    }

    public static string VehicleTitle(LiveVehicleSummaryDto vehicle) =>
        string.Join(" ", new[] { vehicle.Manufacturer, vehicle.Model }.Where(value => !string.IsNullOrWhiteSpace(value)));

    public static string DriverDeviceSummary(LiveVehicleSummaryDto vehicle)
    {
        var driver = vehicle.Driver?.DisplayName ?? "No driver";
        var device = vehicle.Device?.ExternalDeviceId ?? "No device";
        return $"{driver} - {device}";
    }

    public static string MaintenanceAvailability(LiveVehicleDetailDto vehicle) =>
        vehicle.NextMaintenanceScheduledAt is null
            ? "Available"
            : $"Unavailable since {vehicle.NextMaintenanceScheduledAt.Value.ToLocalTime():yyyy-MM-dd HH:mm}";
}
