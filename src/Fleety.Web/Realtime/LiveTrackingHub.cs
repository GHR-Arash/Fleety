using Fleety.Application.LiveTracking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Fleety.Web.Realtime;

[Authorize]
public sealed class LiveTrackingHub(ILiveTrackingRepository liveTracking) : Hub
{
    public async Task SubscribeOrganization()
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);

        if (access.HasFullOrganizationAccess)
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                LiveTrackingGroups.Organization(access.OrganizationId));
            return;
        }

        foreach (var vehicleGroupId in access.VehicleGroupIds)
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                LiveTrackingGroups.VehicleGroup(access.OrganizationId, vehicleGroupId));
        }
    }

    public async Task UnsubscribeOrganization()
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            LiveTrackingGroups.Organization(access.OrganizationId));

        foreach (var vehicleGroupId in access.VehicleGroupIds)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                LiveTrackingGroups.VehicleGroup(access.OrganizationId, vehicleGroupId));
        }
    }

    public async Task SubscribeVehicleGroup(Guid vehicleGroupId)
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);
        EnsureCanAccessVehicleGroup(access, vehicleGroupId);

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            LiveTrackingGroups.VehicleGroup(access.OrganizationId, vehicleGroupId));
    }

    public async Task UnsubscribeVehicleGroup(Guid vehicleGroupId)
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            LiveTrackingGroups.VehicleGroup(access.OrganizationId, vehicleGroupId));
    }

    public async Task SubscribeVehicle(Guid vehicleId)
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);
        await EnsureCanAccessVehicleAsync(access, vehicleId);

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            LiveTrackingGroups.Vehicle(access.OrganizationId, vehicleId));
    }

    public async Task UnsubscribeVehicle(Guid vehicleId)
    {
        var access = LiveTrackingUserAccess.FromClaims(Context.User!);

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            LiveTrackingGroups.Vehicle(access.OrganizationId, vehicleId));
    }

    private static void EnsureCanAccessVehicleGroup(
        LiveTrackingUserAccess access,
        Guid vehicleGroupId)
    {
        if (!access.CanAccessVehicleGroup(vehicleGroupId))
        {
            throw new HubException("Vehicle group is not available to this connection.");
        }
    }

    private async Task EnsureCanAccessVehicleAsync(
        LiveTrackingUserAccess access,
        Guid vehicleId)
    {
        var vehicle = await liveTracking.GetVehicleAsync(
            access.OrganizationId,
            vehicleId,
            Context.ConnectionAborted);

        if (vehicle is null || !access.CanAccessVehicleGroup(vehicle.VehicleGroupId))
        {
            throw new HubException("Vehicle is not available to this connection.");
        }
    }
}
