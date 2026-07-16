using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class TripsEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/trips");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsTripSummaries()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid(), plateNumber: "TRIP-1");
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([trip]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<TripSummaryDto[]>("/api/trips");

        var result = Assert.Single(results!);
        Assert.Equal("TRIP-1", result.Vehicle.PlateNumber);
        Assert.Equal(TripStatuses.Completed, result.Status);
    }

    [Fact]
    public async Task Detail_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([trip]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [Guid.NewGuid()]);

        using var response = await client.GetAsync($"/api/trips/{trip.TripId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Route_ReturnsTripRoutePoints()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        var routePointId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository(
            [trip],
            [
                new TripRoutePointDto(
                    routePointId,
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    35.6892,
                    51.3890,
                    42,
                    87,
                    1)
            ]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<TripRoutePointDto[]>($"/api/trips/{trip.TripId}/route");

        Assert.Equal(routePointId, Assert.Single(results!).RoutePointId);
    }

    [Fact]
    public async Task Export_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/trips/export.csv");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Export_ReturnsCsvAttachment()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid(), plateNumber: "CSV-1");
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([trip]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.GetAsync("/api/trips/export.csv");
        var csv = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.EndsWith(".csv", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName, StringComparison.Ordinal);
        Assert.Contains("TripId,VehicleId,VehicleGroupId", csv);
        Assert.Contains("CSV-1", csv);
    }

    [Fact]
    public async Task Export_AppliesFilters()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = Guid.NewGuid();
        var matching = NewTripRow(organizationId.Value, Guid.NewGuid(), vehicleId: vehicleId, plateNumber: "MATCH");
        var blocked = NewTripRow(organizationId.Value, Guid.NewGuid(), plateNumber: "OTHER");
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([matching, blocked]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var csv = await client.GetStringAsync($"/api/trips/export.csv?vehicleId={vehicleId}");

        Assert.Contains("MATCH", csv);
        Assert.DoesNotContain("OTHER", csv);
    }

    [Fact]
    public async Task Export_NarrowsRowsByVehicleGroupClaims()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var allowed = NewTripRow(organizationId.Value, allowedGroupId, plateNumber: "ALLOW");
        var blocked = NewTripRow(organizationId.Value, blockedGroupId, plateNumber: "BLOCK");
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([allowed, blocked]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        var csv = await client.GetStringAsync("/api/trips/export.csv");

        Assert.Contains("ALLOW", csv);
        Assert.DoesNotContain("BLOCK", csv);
    }

    [Fact]
    public async Task Recalculate_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.PostAsync($"/api/trips/{Guid.NewGuid()}/recalculate", content: null);

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Recalculate_ReturnsCurrentTripDetail()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = Guid.NewGuid();
        var vehicleId = VehicleId.New();
        var start = NewTelemetry(organizationId, vehicleId, DateTimeOffset.UtcNow.AddMinutes(-30), 35.6892, 51.3890);
        var end = NewTelemetry(organizationId, vehicleId, start.DeviceTimestamp.AddMinutes(10), 35.6940, 51.4020);
        var persistedTrip = new Trip(TripId.New(), start);
        persistedTrip.ApplyTelemetry(end, isMoving: true);
        var trip = NewTripRow(persistedTrip, vehicleGroupId, "RECALC-1");
        await using var app = CreateAuthenticatedApp(
            new InMemoryTripHistoryRepository([trip]),
            tripRepository: new InMemoryTripRepository([persistedTrip]),
            telemetryRepository: new InMemoryTelemetryRecordRepository([start, end]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsync($"/api/trips/{trip.TripId}/recalculate", content: null);
        var result = await response.Content.ReadFromJsonAsync<TripRecalculationResultDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(trip.TripId, result?.TripId);
        Assert.Equal("RECALC-1", result?.Trip.Vehicle.PlateNumber);
    }

    [Fact]
    public async Task Recalculate_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var trip = NewTripRow(organizationId.Value, Guid.NewGuid());
        var audit = new CapturingAuditWriter();
        await using var app = CreateAuthenticatedApp(new InMemoryTripHistoryRepository([trip]), audit);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [Guid.NewGuid()]);

        using var response = await client.PostAsync($"/api/trips/{trip.TripId}/recalculate", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(audit.Records);
    }

    [Fact]
    public async Task Recalculate_WritesAuditRecord()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = Guid.NewGuid();
        var vehicleId = VehicleId.New();
        var start = NewTelemetry(organizationId, vehicleId, DateTimeOffset.UtcNow.AddMinutes(-30), 35.6892, 51.3890);
        var end = NewTelemetry(organizationId, vehicleId, start.DeviceTimestamp.AddMinutes(10), 35.6940, 51.4020);
        var persistedTrip = new Trip(TripId.New(), start);
        persistedTrip.ApplyTelemetry(end, isMoving: true);
        var trip = NewTripRow(persistedTrip, vehicleGroupId);
        var audit = new CapturingAuditWriter();
        await using var app = CreateAuthenticatedApp(
            new InMemoryTripHistoryRepository([trip]),
            audit,
            new InMemoryTripRepository([persistedTrip]),
            new InMemoryTelemetryRecordRepository([start, end]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsync($"/api/trips/{trip.TripId}/recalculate", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var record = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.TripRecalculationRequested, record.Action);
        Assert.Equal(AuditTargetTypes.Trip, record.TargetType);
        Assert.Equal(trip.TripId, record.TargetId);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryTripHistoryRepository tripHistoryRepository,
        IAuditWriter? auditWriter = null,
        ITripRepository? tripRepository = null,
        ITelemetryRecordRepository? telemetryRepository = null)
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

                    services.RemoveAll<ITripHistoryRepository>();
                    services.AddSingleton<ITripHistoryRepository>(tripHistoryRepository);
                    services.RemoveAll<ITripRepository>();
                    services.AddSingleton<ITripRepository>(tripRepository ?? new InMemoryTripRepository([]));
                    services.RemoveAll<ITelemetryRecordRepository>();
                    services.AddSingleton<ITelemetryRecordRepository>(telemetryRepository ?? new InMemoryTelemetryRecordRepository([]));
                    services.RemoveAll<IAuditWriter>();
                    services.AddSingleton(auditWriter ?? NullAuditWriter.Instance);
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

    private static TripHistoryReadModel NewTripRow(
        Guid organizationId,
        Guid vehicleGroupId,
        string plateNumber = "TRIP-1",
        Guid? vehicleId = null,
        Guid? driverId = null)
    {
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var endedAt = startedAt.AddMinutes(20);

        return new TripHistoryReadModel(
            Guid.NewGuid(),
            organizationId,
            vehicleId ?? Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            driverId ?? Guid.NewGuid(),
            "Driver One",
            TripStatuses.Completed,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            startedAt,
            endedAt,
            endedAt,
            1200,
            3);
    }

    private static TripHistoryReadModel NewTripRow(
        Trip trip,
        Guid vehicleGroupId,
        string plateNumber = "TRIP-1") =>
        new(
            trip.Id.Value,
            trip.OrganizationId.Value,
            trip.VehicleId.Value,
            vehicleGroupId,
            plateNumber,
            trip.DriverId?.Value,
            trip.DriverId is null ? null : "Driver One",
            trip.Status,
            trip.StartTelemetryRecordId.Value,
            trip.EndTelemetryRecordId?.Value,
            trip.LastTelemetryRecordId.Value,
            trip.StartedAt,
            trip.EndedAt,
            trip.LastTelemetryAt,
            trip.DistanceMeters,
            trip.RoutePointCount);

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(1),
            latitude,
            longitude,
            speedKph: 42,
            ignitionOn: true);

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

    private sealed class InMemoryTripHistoryRepository(
        IEnumerable<TripHistoryReadModel> trips,
        IEnumerable<TripRoutePointDto>? route = null)
        : ITripHistoryRepository
    {
        private readonly List<TripHistoryReadModel> trips = trips.ToList();
        private readonly List<TripRoutePointDto> route = route?.ToList() ?? [];

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            var rows = trips
                .Where(trip => trip.OrganizationId == query.OrganizationId)
                .Where(trip => query.VehicleId is null || trip.VehicleId == query.VehicleId)
                .Where(trip => query.DriverId is null || trip.DriverId == query.DriverId)
                .Where(trip => query.VehicleGroupId is null || trip.VehicleGroupId == query.VehicleGroupId)
                .Where(trip => query.Status is null || trip.Status == query.Status)
                .Where(trip => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(trip.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TripHistoryReadModel>>(rows);
        }

        public Task<TripHistoryReadModel?> GetAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.TripId == tripId));
        }

        public Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TripRoutePointDto>>(route.ToArray());
        }
    }

    private sealed class CapturingAuditWriter : IAuditWriter
    {
        public List<CapturedAuditRecord> Records { get; } = [];

        public Task RecordAsync(
            string action,
            string targetType,
            Guid targetId,
            IReadOnlyDictionary<string, object?> metadata,
            CancellationToken cancellationToken)
        {
            Records.Add(new CapturedAuditRecord(action, targetType, targetId));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed record CapturedAuditRecord(string Action, string TargetType, Guid TargetId);

    private sealed class InMemoryTripRepository(IEnumerable<Trip> trips) : ITripRepository
    {
        private readonly List<Trip> trips = trips.ToList();

        public Task<Trip?> GetByIdAsync(
            OrganizationId organizationId,
            TripId tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.Id == tripId));
        }

        public Task<Trip?> GetActiveByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.VehicleId == vehicleId
                && trip.IsActive));
        }

        public Task AddAsync(Trip trip, CancellationToken cancellationToken)
        {
            trips.Add(trip);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryTelemetryRecordRepository(IEnumerable<TelemetryRecord> records)
        : ITelemetryRecordRepository
    {
        private readonly List<TelemetryRecord> records = records.ToList();

        public Task AddAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
        {
            records.Add(telemetryRecord);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByIdempotencyKeyAsync(
            OrganizationId organizationId,
            TrackingDeviceId trackingDeviceId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(records.Any(record =>
                record.OrganizationId == organizationId
                && record.TrackingDeviceId == trackingDeviceId
                && record.IdempotencyKey == idempotencyKey));
        }

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            var result = records
                .Where(record => record.OrganizationId == organizationId && record.VehicleId == vehicleId)
                .OrderByDescending(record => record.DeviceTimestamp)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(result);
        }

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleTimeRangeAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken)
        {
            var result = records
                .Where(record =>
                    record.OrganizationId == organizationId
                    && record.VehicleId == vehicleId
                    && record.DeviceTimestamp >= from
                    && record.DeviceTimestamp <= to)
                .OrderBy(record => record.DeviceTimestamp)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(result);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
