using Fleety.Application.LiveTracking;
using Fleety.Application.Operations;
using Fleety.Domain.Telemetry;
using Microsoft.AspNetCore.SignalR;

namespace Fleety.Web.Realtime;

public sealed class SignalRLiveTrackingUpdatePublisher(
    IHubContext<LiveTrackingHub> hubContext,
    ILiveTrackingRepository liveTracking,
    IOperationalTelemetryMetrics telemetryMetrics)
    : ILiveTrackingUpdatePublisher
{
    public async Task PublishVehicleStateUpdatedAsync(
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken)
    {
        var vehicle = await liveTracking.GetVehicleAsync(
            latestVehicleState.OrganizationId.Value,
            latestVehicleState.VehicleId.Value,
            cancellationToken);

        if (vehicle is null)
        {
            throw new InvalidOperationException("Live vehicle was not found for latest state publishing.");
        }

        var publishedAt = DateTimeOffset.UtcNow;
        var message = new VehicleStateUpdated(
            latestVehicleState.OrganizationId.Value,
            latestVehicleState.VehicleId.Value,
            vehicle.VehicleGroupId,
            latestVehicleState.Status,
            latestVehicleState.Latitude,
            latestVehicleState.Longitude,
            latestVehicleState.SpeedKph,
            latestVehicleState.HeadingDegrees,
            latestVehicleState.IgnitionOn,
            latestVehicleState.DeviceTimestamp,
            latestVehicleState.ReceivedAt,
            latestVehicleState.UpdatedAt,
            publishedAt,
            latestVehicleState.IsStale);

        await hubContext.Clients.Groups(
                LiveTrackingGroups.Organization(message.OrganizationId),
                LiveTrackingGroups.VehicleGroup(message.OrganizationId, message.VehicleGroupId),
                LiveTrackingGroups.Vehicle(message.OrganizationId, message.VehicleId))
            .SendAsync("VehicleStateUpdated", message, cancellationToken);

        telemetryMetrics.RecordLiveTelemetryPublished(new TelemetryLatencySample(
            latestVehicleState.ReceivedAt,
            latestVehicleState.UpdatedAt,
            publishedAt));
    }
}
