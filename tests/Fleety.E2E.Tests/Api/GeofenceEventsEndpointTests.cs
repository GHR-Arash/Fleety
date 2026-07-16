using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Geofences;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class GeofenceEventsEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/geofence-events");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsAuthorizedFilteredEvents()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var geofenceId = Guid.NewGuid();
        var matching = NewEventRow(
            organizationId.Value,
            allowedGroupId,
            vehicleId,
            geofenceId,
            "ALLOW",
            GeofenceEventTypes.Entered,
            Timestamp(11));
        var blocked = NewEventRow(
            organizationId.Value,
            blockedGroupId,
            Guid.NewGuid(),
            geofenceId,
            "BLOCK",
            GeofenceEventTypes.Entered,
            Timestamp(11));
        await using var app = CreateAuthenticatedApp(new InMemoryGeofenceEventHistoryRepository([matching, blocked]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        var results = await client.GetFromJsonAsync<GeofenceEventHistoryDto[]>(
            $"/api/geofence-events?vehicleId={vehicleId}&geofenceId={geofenceId}&eventType={GeofenceEventTypes.Entered}&from={Uri.EscapeDataString(Timestamp(10).ToString("O"))}&to={Uri.EscapeDataString(Timestamp(12).ToString("O"))}");

        var result = Assert.Single(results!);
        Assert.Equal(matching.EventId, result.EventId);
        Assert.Equal("ALLOW", result.Vehicle.PlateNumber);
        Assert.Equal("Depot", result.Geofence.Name);
        Assert.Equal(GeofenceEventTypes.Entered, result.EventType);
    }

    [Fact]
    public async Task List_ReturnsEmptyForUnauthorizedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var blocked = NewEventRow(
            organizationId.Value,
            blockedGroupId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "BLOCK",
            GeofenceEventTypes.Entered,
            Timestamp(11));
        await using var app = CreateAuthenticatedApp(new InMemoryGeofenceEventHistoryRepository([blocked]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        var results = await client.GetFromJsonAsync<GeofenceEventHistoryDto[]>(
            $"/api/geofence-events?vehicleGroupId={blockedGroupId}");

        Assert.Empty(results!);
    }

    [Fact]
    public async Task Export_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/geofence-events/export.csv");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Export_ReturnsCsvAttachmentWithAuthorizedRows()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var allowed = NewEventRow(
            organizationId.Value,
            allowedGroupId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "CSV-ALLOW",
            GeofenceEventTypes.Exited,
            Timestamp(11));
        var blocked = NewEventRow(
            organizationId.Value,
            blockedGroupId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "CSV-BLOCK",
            GeofenceEventTypes.Exited,
            Timestamp(11));
        await using var app = CreateAuthenticatedApp(new InMemoryGeofenceEventHistoryRepository([allowed, blocked]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        using var response = await client.GetAsync($"/api/geofence-events/export.csv?eventType={GeofenceEventTypes.Exited}");
        var csv = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.EndsWith(".csv", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName, StringComparison.Ordinal);
        Assert.Contains("EventId,OrganizationId,VehicleId", csv);
        Assert.Contains("CSV-ALLOW", csv);
        Assert.DoesNotContain("CSV-BLOCK", csv);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryGeofenceEventHistoryRepository repository)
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

                    services.RemoveAll<IGeofenceEventHistoryRepository>();
                    services.AddSingleton<IGeofenceEventHistoryRepository>(repository);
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

    private static GeofenceEventHistoryReadModel NewEventRow(
        Guid organizationId,
        Guid vehicleGroupId,
        Guid vehicleId,
        Guid geofenceId,
        string plateNumber,
        string eventType,
        DateTimeOffset occurredAt)
    {
        return new GeofenceEventHistoryReadModel(
            Guid.NewGuid(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            plateNumber,
            geofenceId,
            "Depot",
            "Operations",
            eventType,
            occurredAt,
            Guid.NewGuid(),
            35.6892,
            51.3890);
    }

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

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

    private sealed class InMemoryGeofenceEventHistoryRepository(
        IEnumerable<GeofenceEventHistoryReadModel> events)
        : IGeofenceEventHistoryRepository
    {
        private readonly List<GeofenceEventHistoryReadModel> events = events.ToList();

        public Task<IReadOnlyCollection<GeofenceEventHistoryReadModel>> ListAsync(
            GeofenceEventHistoryQuery query,
            CancellationToken cancellationToken)
        {
            var rows = events
                .Where(geofenceEvent => geofenceEvent.OrganizationId == query.OrganizationId)
                .Where(geofenceEvent => query.VehicleId is null || geofenceEvent.VehicleId == query.VehicleId)
                .Where(geofenceEvent => query.VehicleGroupId is null || geofenceEvent.VehicleGroupId == query.VehicleGroupId)
                .Where(geofenceEvent => query.GeofenceId is null || geofenceEvent.GeofenceId == query.GeofenceId)
                .Where(geofenceEvent => query.EventType is null || geofenceEvent.EventType == query.EventType)
                .Where(geofenceEvent => query.From is null || geofenceEvent.OccurredAt >= query.From.Value)
                .Where(geofenceEvent => query.To is null || geofenceEvent.OccurredAt <= query.To.Value)
                .Where(geofenceEvent => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(geofenceEvent.VehicleGroupId))
                .OrderByDescending(geofenceEvent => geofenceEvent.OccurredAt)
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<GeofenceEventHistoryReadModel>>(rows);
        }
    }
}
