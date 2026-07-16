using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class TrackingDevicesEndpoint
{
    public static IEndpointRouteBuilder MapTrackingDevicesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/devices")
            .RequireAuthorization();

        group.MapGet("/", async (
            TrackingDeviceService devices,
            CancellationToken cancellationToken) =>
        {
            var results = await devices.ListAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{deviceId:guid}", async (
            Guid deviceId,
            TrackingDeviceService devices,
            CancellationToken cancellationToken) =>
        {
            var result = await devices.GetAsync(deviceId, cancellationToken);
            return ToHttpResult(result);
        });

        group.MapPost("/", async (
            CreateTrackingDeviceRequest request,
            TrackingDeviceService devices,
            CancellationToken cancellationToken) =>
        {
            var result = await devices.CreateAsync(request, cancellationToken);
            return ToSecretHttpResult(result, created: true);
        });

        group.MapPut("/{deviceId:guid}/status", async (
            Guid deviceId,
            UpdateTrackingDeviceStatusBody body,
            TrackingDeviceService devices,
            CancellationToken cancellationToken) =>
        {
            var result = await devices.UpdateStatusAsync(
                new UpdateTrackingDeviceStatusRequest(deviceId, body.Status),
                cancellationToken);

            return ToHttpResult(result);
        });

        group.MapPost("/{deviceId:guid}/rotate-secret", async (
            Guid deviceId,
            TrackingDeviceService devices,
            CancellationToken cancellationToken) =>
        {
            var result = await devices.RotateSecretAsync(deviceId, cancellationToken);
            return ToSecretHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(ApplicationResult<TrackingDeviceDto> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return ToErrorHttpResult(result.Error);
    }

    private static IResult ToSecretHttpResult(
        ApplicationResult<TrackingDeviceSecretDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/devices/{result.Value.Device.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return ToErrorHttpResult(result.Error);
    }

    private static IResult ToErrorHttpResult(ApplicationError? error)
    {
        return error?.Code switch
        {
            "validation_error" => Results.BadRequest(error),
            "conflict" => Results.Conflict(error),
            "not_found" => Results.NotFound(error),
            _ => Results.Problem(error?.Message)
        };
    }

    public sealed record UpdateTrackingDeviceStatusBody(string Status);
}
