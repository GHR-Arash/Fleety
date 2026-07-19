using Fleety.Domain.Telemetry;

namespace Fleety.Application.LiveTracking;

public sealed record VehicleStateUpdated(
    Guid OrganizationId,
    Guid VehicleId,
    Guid VehicleGroupId,
    string Status,
    double Latitude,
    double Longitude,
    double? SpeedKph,
    double? HeadingDegrees,
    bool? IgnitionOn,
    DateTimeOffset DeviceTimestamp,
    DateTimeOffset ReceivedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset PublishedAt,
    bool IsStale);

public interface ILiveTrackingUpdatePublisher
{
    Task PublishVehicleStateUpdatedAsync(
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken);
}

public sealed class NullLiveTrackingUpdatePublisher : ILiveTrackingUpdatePublisher
{
    public static NullLiveTrackingUpdatePublisher Instance { get; } = new();

    private NullLiveTrackingUpdatePublisher()
    {
    }

    public Task PublishVehicleStateUpdatedAsync(
        LatestVehicleState latestVehicleState,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
