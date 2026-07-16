using Fleety.Application.Common;
using Fleety.Application.Fleet;

namespace Fleety.Web.Api;

public static class DriversEndpoint
{
    public static IEndpointRouteBuilder MapDriversEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/drivers")
            .RequireAuthorization();

        group.MapGet("/", async (
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var results = await drivers.ListActiveAsync(cancellationToken);
            return Results.Ok(results);
        });

        group.MapGet("/{driverId:guid}", async (
            Guid driverId,
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var result = await drivers.GetAsync(driverId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        group.MapPost("/", async (
            CreateDriverRequest request,
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var result = await drivers.CreateAsync(request, cancellationToken);
            return ToHttpResult(result, created: true);
        });

        group.MapPut("/{driverId:guid}", async (
            Guid driverId,
            UpdateDriverBody body,
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var result = await drivers.UpdateAsync(
                new UpdateDriverRequest(
                    driverId,
                    body.DisplayName,
                    body.Email,
                    body.PhoneNumber,
                    body.LicenseNumber,
                    body.LicenseExpiresOn),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapPut("/{driverId:guid}/status", async (
            Guid driverId,
            UpdateDriverStatusBody body,
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var result = await drivers.UpdateStatusAsync(
                new UpdateDriverStatusRequest(driverId, body.Status),
                cancellationToken);

            return ToHttpResult(result, created: false);
        });

        group.MapDelete("/{driverId:guid}", async (
            Guid driverId,
            DriverService drivers,
            CancellationToken cancellationToken) =>
        {
            var result = await drivers.ArchiveAsync(driverId, cancellationToken);
            return ToHttpResult(result, created: false);
        });

        return endpoints;
    }

    private static IResult ToHttpResult(
        ApplicationResult<DriverDto> result,
        bool created)
    {
        if (result.IsSuccess)
        {
            return created
                ? Results.Created($"/api/drivers/{result.Value.Id}", result.Value)
                : Results.Ok(result.Value);
        }

        return result.Error?.Code switch
        {
            "validation_error" => Results.BadRequest(result.Error),
            "conflict" => Results.Conflict(result.Error),
            "not_found" => Results.NotFound(result.Error),
            _ => Results.Problem(result.Error?.Message)
        };
    }

    public sealed record UpdateDriverBody(
        string DisplayName,
        string? Email,
        string? PhoneNumber,
        string? LicenseNumber,
        DateOnly? LicenseExpiresOn);

    public sealed record UpdateDriverStatusBody(string Status);
}
