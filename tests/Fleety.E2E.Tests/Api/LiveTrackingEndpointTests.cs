using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class LiveTrackingEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/live/vehicles");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsLiveVehicleSummaries()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicleRow(organizationId.Value, Guid.NewGuid(), plateNumber: "LIVE-1");
        await using var app = CreateAuthenticatedApp(new InMemoryLiveTrackingRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<LiveVehicleSummaryDto[]>("/api/live/vehicles");

        var result = Assert.Single(results!);
        Assert.Equal("LIVE-1", result.PlateNumber);
        Assert.Equal(LatestVehicleStateStatuses.Moving, result.Status);
    }

    [Fact]
    public async Task Detail_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicleRow(organizationId.Value, Guid.NewGuid());
        await using var app = CreateAuthenticatedApp(new InMemoryLiveTrackingRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [Guid.NewGuid()]);

        using var response = await client.GetAsync($"/api/live/vehicles/{vehicle.VehicleId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Trail_ReturnsRecentPoints()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicleRow(organizationId.Value, Guid.NewGuid());
        var telemetryRecordId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryLiveTrackingRepository(
            [vehicle],
            [
                new LiveVehicleTrailPointDto(
                    telemetryRecordId,
                    DateTimeOffset.UtcNow.AddSeconds(-30),
                    DateTimeOffset.UtcNow,
                    35.6892,
                    51.3890,
                    42,
                    87,
                    true)
            ]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<LiveVehicleTrailPointDto[]>(
            $"/api/live/vehicles/{vehicle.VehicleId}/trail?limit=10");

        var result = Assert.Single(results!);
        Assert.Equal(telemetryRecordId, result.TelemetryRecordId);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryLiveTrackingRepository liveTrackingRepository)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                        options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.AuthenticationScheme,
                        _ => { });

                    services.RemoveAll<ILiveTrackingRepository>();
                    services.AddSingleton<ILiveTrackingRepository>(liveTrackingRepository);
                });
            });
    }

    private static void AddAuthHeaders(HttpClient client, Guid organizationId, IReadOnlyCollection<Guid>? groupIds = null)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

        foreach (var groupId in groupIds ?? [])
        {
            client.DefaultRequestHeaders.Add("X-Test-VehicleGroupId", groupId.ToString());
        }
    }

    private static LiveVehicleReadModel NewVehicleRow(
        Guid organizationId,
        Guid vehicleGroupId,
        string plateNumber = "LIVE-1")
    {
        return new LiveVehicleReadModel(
            Guid.NewGuid(),
            organizationId,
            vehicleGroupId,
            plateNumber,
            Vin: null,
            Manufacturer: "Fleety",
            Model: "Verifier",
            ProductionYear: 2026,
            Type: "Van",
            FuelType: "Gasoline",
            Odometer: 100,
            EngineHours: 10,
            Capacity: 2,
            LatestStatus: LatestVehicleStateStatuses.Moving,
            Latitude: 35.6892,
            Longitude: 51.3890,
            SpeedKph: 42,
            HeadingDegrees: 87,
            IgnitionOn: true,
            DeviceTimestamp: DateTimeOffset.UtcNow,
            ReceivedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            IsStale: false,
            DriverId: Guid.NewGuid(),
            DriverDisplayName: "Driver One",
            DeviceId: Guid.NewGuid(),
            DeviceExternalDeviceId: "tracker-001",
            DeviceProtocol: "HttpJson");
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string AuthenticationScheme = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-OrganizationId", out var organizationId)
                || !Request.Headers.TryGetValue("X-Test-UserId", out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Role, FleetyRoles.Dispatcher)
            };

            foreach (var groupId in Request.Headers["X-Test-VehicleGroupId"])
            {
                claims.Add(new Claim(FleetyClaimTypes.VehicleGroupId, groupId!));
            }

            var identity = new ClaimsIdentity(claims, AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class InMemoryLiveTrackingRepository(
        IEnumerable<LiveVehicleReadModel> vehicles,
        IEnumerable<LiveVehicleTrailPointDto>? trail = null)
        : ILiveTrackingRepository
    {
        private readonly List<LiveVehicleReadModel> vehicles = vehicles.ToList();
        private readonly List<LiveVehicleTrailPointDto> trail = trail?.ToList() ?? [];

        public Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(
            LiveVehicleQuery query,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<LiveVehicleReadModel>>(
                vehicles.Where(vehicle => vehicle.OrganizationId == query.OrganizationId).ToArray());
        }

        public Task<LiveVehicleReadModel?> GetVehicleAsync(
            Guid organizationId,
            Guid vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.VehicleId == vehicleId));
        }

        public Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(
            LiveVehicleTrailQuery query,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>(
                trail.Take(query.Limit).ToArray());
        }
    }
}
