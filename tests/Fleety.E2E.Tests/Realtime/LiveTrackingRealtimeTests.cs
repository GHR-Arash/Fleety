using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Application.Operations;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Web.Components.LiveTracking;
using Fleety.Web.Realtime;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Realtime;

public sealed class LiveTrackingRealtimeTests
{
    [Fact]
    public void LiveTrackingGroups_UsesDeterministicNames()
    {
        var organizationId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var vehicleGroupId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var vehicleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        Assert.Equal($"org:{organizationId}", LiveTrackingGroups.Organization(organizationId));
        Assert.Equal($"org:{organizationId}:group:{vehicleGroupId}", LiveTrackingGroups.VehicleGroup(organizationId, vehicleGroupId));
        Assert.Equal($"org:{organizationId}:vehicle:{vehicleId}", LiveTrackingGroups.Vehicle(organizationId, vehicleId));
    }

    [Fact]
    public void LiveTrackingUserAccess_AllowsFullOrganizationWhenNoGroupClaimsExist()
    {
        var access = LiveTrackingUserAccess.FromClaims(NewPrincipal(OrganizationId.New().Value, UserId.New().Value));

        Assert.True(access.HasFullOrganizationAccess);
        Assert.True(access.CanAccessVehicleGroup(Guid.NewGuid()));
    }

    [Fact]
    public void LiveTrackingUserAccess_RestrictsVehicleGroupsWhenClaimsExist()
    {
        var allowedGroupId = Guid.NewGuid();
        var access = LiveTrackingUserAccess.FromClaims(
            NewPrincipal(OrganizationId.New().Value, UserId.New().Value, [allowedGroupId]));

        Assert.False(access.HasFullOrganizationAccess);
        Assert.True(access.CanAccessVehicleGroup(allowedGroupId));
        Assert.False(access.CanAccessVehicleGroup(Guid.NewGuid()));
    }

    [Fact]
    public async Task Hub_SubscribeVehicleGroupRejectsUnauthorizedGroup()
    {
        var organizationId = OrganizationId.New().Value;
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var hub = NewHub(
            NewPrincipal(organizationId, UserId.New().Value, [allowedGroupId]),
            new InMemoryLiveTrackingRepository([]),
            out _);

        await Assert.ThrowsAsync<HubException>(() => hub.SubscribeVehicleGroup(blockedGroupId));
    }

    [Fact]
    public async Task Hub_SubscribeVehicleAddsConnectionToVehicleGroup()
    {
        var organizationId = OrganizationId.New().Value;
        var vehicleGroupId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var groups = new CapturingGroupManager();
        var hub = NewHub(
            NewPrincipal(organizationId, UserId.New().Value, [vehicleGroupId]),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId, vehicleGroupId, vehicleId)
            ]),
            out groups);

        await hub.SubscribeVehicle(vehicleId);

        Assert.Contains(groups.Added, entry =>
            entry.GroupName == LiveTrackingGroups.Vehicle(organizationId, vehicleId));
    }

    [Fact]
    public async Task Publisher_SendsVehicleStateUpdatedToOrganizationGroupVehicleGroupAndVehicle()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var vehicleId = VehicleId.New();
        var record = NewTelemetryRecord(organizationId, vehicleId);
        var latestState = new LatestVehicleState(record, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow);
        var hubContext = new CapturingHubContext();
        var metrics = new CapturingOperationalTelemetryMetrics();
        var publisher = new SignalRLiveTrackingUpdatePublisher(
            hubContext,
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            metrics);

        await publisher.PublishVehicleStateUpdatedAsync(latestState, CancellationToken.None);

        Assert.Equal(
            [
                LiveTrackingGroups.Organization(organizationId.Value),
                LiveTrackingGroups.VehicleGroup(organizationId.Value, vehicleGroupId.Value),
                LiveTrackingGroups.Vehicle(organizationId.Value, vehicleId.Value)
            ],
            hubContext.ClientProxy.Groups);
        Assert.Equal("VehicleStateUpdated", hubContext.ClientProxy.Method);
        var message = Assert.IsType<VehicleStateUpdated>(Assert.Single(hubContext.ClientProxy.Arguments));
        Assert.Equal(vehicleGroupId.Value, message.VehicleGroupId);
        Assert.Equal(LatestVehicleStateStatuses.Moving, message.Status);
        Assert.True(message.PublishedAt >= latestState.UpdatedAt);
        Assert.NotNull(metrics.LastSample);
        Assert.Equal(latestState.ReceivedAt, metrics.LastSample.ReceivedAt);
        Assert.Equal(latestState.UpdatedAt, metrics.LastSample.ProcessedAt);
        Assert.Equal(message.PublishedAt, metrics.LastSample.PublishedAt);
    }

    [Fact]
    public async Task Publisher_SendsGeofenceEventOccurredToOrganizationGroupVehicleGroupAndVehicle()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var geofenceEvent = new GeofenceEvent(
            GeofenceEventId.New(),
            organizationId,
            vehicleId,
            geofenceId,
            TelemetryRecordId.New(),
            GeofenceEventTypes.Entered,
            DateTimeOffset.UtcNow.AddSeconds(-5),
            35.6892,
            51.3890);
        var hubContext = new CapturingHubContext();
        var publisher = new SignalRGeofenceEventPublisher(
            hubContext,
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            new InMemoryGeofenceRepository([
                new Geofence(
                    geofenceId,
                    organizationId,
                    "Depot Yard",
                    "Depot",
                    35.6892,
                    51.3890,
                    250,
                    [vehicleGroupId])
            ]));

        await publisher.PublishGeofenceEventsAsync([geofenceEvent], CancellationToken.None);

        Assert.Equal(
            [
                LiveTrackingGroups.Organization(organizationId.Value),
                LiveTrackingGroups.VehicleGroup(organizationId.Value, vehicleGroupId.Value),
                LiveTrackingGroups.Vehicle(organizationId.Value, vehicleId.Value)
            ],
            hubContext.ClientProxy.Groups);
        Assert.Equal("GeofenceEventOccurred", hubContext.ClientProxy.Method);
        var message = Assert.IsType<GeofenceEventOccurred>(Assert.Single(hubContext.ClientProxy.Arguments));
        Assert.Equal(geofenceEvent.Id.Value, message.EventId);
        Assert.Equal(vehicleGroupId.Value, message.VehicleGroupId);
        Assert.Equal("LIVE-1", message.PlateNumber);
        Assert.Equal("Depot Yard", message.GeofenceName);
        Assert.Equal("Depot", message.GeofenceCategory);
        Assert.Equal(GeofenceEventTypes.Entered, message.EventType);
    }

    [Fact]
    public void LiveVehicleStateUpdater_AppliesMatchingUpdateAndPreservesMetadata()
    {
        var vehicleId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var vehicleGroupId = Guid.NewGuid();
        var updatedAt = DateTimeOffset.UtcNow;
        var vehicles = new List<LiveVehicleSummaryDto>
        {
            NewVehicleSummary(organizationId, vehicleGroupId, vehicleId)
        };
        var update = new VehicleStateUpdated(
            organizationId,
            vehicleId,
            vehicleGroupId,
            LatestVehicleStateStatuses.Idle,
            35.7,
            51.4,
            3.5,
            180,
            true,
            updatedAt.AddSeconds(-2),
            updatedAt.AddSeconds(-1),
            updatedAt,
            updatedAt.AddMilliseconds(25),
            IsStale: false);

        var applied = LiveVehicleStateUpdater.Apply(vehicles, update);

        Assert.True(applied);
        var vehicle = Assert.Single(vehicles);
        Assert.Equal("LIVE-1", vehicle.PlateNumber);
        Assert.Equal("Fleety", vehicle.Manufacturer);
        Assert.Equal(LatestVehicleStateStatuses.Idle, vehicle.Status);
        Assert.Equal(35.7, vehicle.Latitude);
        Assert.Equal(51.4, vehicle.Longitude);
        Assert.Equal(3.5, vehicle.SpeedKph);
        Assert.Equal(180, vehicle.HeadingDegrees);
        Assert.True(vehicle.IgnitionOn);
        Assert.Equal(updatedAt, vehicle.UpdatedAt);
    }

    [Fact]
    public void LiveVehicleStateUpdater_IgnoresUnknownVehicle()
    {
        var vehicle = NewVehicleSummary(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var vehicles = new List<LiveVehicleSummaryDto> { vehicle };
        var update = new VehicleStateUpdated(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            LatestVehicleStateStatuses.Moving,
            35.7,
            51.4,
            10,
            90,
            true,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            IsStale: false);

        var applied = LiveVehicleStateUpdater.Apply(vehicles, update);

        Assert.False(applied);
        Assert.Same(vehicle, Assert.Single(vehicles));
    }

    [Fact]
    public async Task Hub_NegotiateRejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.PostAsync(
            "/hubs/live-tracking/negotiate?negotiateVersion=1",
            content: null);

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect or HttpStatusCode.NotFound,
            $"Expected 401, 302, or 404 status-pages rejection, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Hub_NegotiateAcceptsAuthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>()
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
                });
            });
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", OrganizationId.New().Value.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", UserId.New().Value.ToString());

        using var response = await client.PostAsync(
            "/hubs/live-tracking/negotiate?negotiateVersion=1",
            content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static LiveTrackingHub NewHub(
        ClaimsPrincipal principal,
        ILiveTrackingRepository repository,
        out CapturingGroupManager groupManager)
    {
        groupManager = new CapturingGroupManager();
        return new LiveTrackingHub(repository)
        {
            Context = new TestHubCallerContext(principal, "connection-1"),
            Groups = groupManager
        };
    }

    private static ClaimsPrincipal NewPrincipal(
        Guid organizationId,
        Guid userId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
    {
        var claims = new List<Claim>
        {
            new(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, FleetyRoles.Dispatcher)
        };

        foreach (var vehicleGroupId in vehicleGroupIds ?? [])
        {
            claims.Add(new Claim(FleetyClaimTypes.VehicleGroupId, vehicleGroupId.ToString()));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private static LiveVehicleReadModel NewVehicleReadModel(Guid organizationId, Guid vehicleGroupId, Guid vehicleId) =>
        new(
            vehicleId,
            organizationId,
            vehicleGroupId,
            "LIVE-1",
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
            DriverId: null,
            DriverDisplayName: null,
            DeviceId: null,
            DeviceExternalDeviceId: null,
            DeviceProtocol: null);

    private static LiveVehicleSummaryDto NewVehicleSummary(Guid organizationId, Guid vehicleGroupId, Guid vehicleId) =>
        new(
            vehicleId,
            organizationId,
            vehicleGroupId,
            "LIVE-1",
            "Fleety",
            "Verifier",
            LatestVehicleStateStatuses.Moving,
            35.6892,
            51.3890,
            42,
            87,
            true,
            DateTimeOffset.UtcNow.AddSeconds(-5),
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            IsStale: false,
            Driver: null,
            Device: null);

    private static TelemetryRecord NewTelemetryRecord(OrganizationId organizationId, VehicleId vehicleId) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.UtcNow.AddSeconds(-5),
            DateTimeOffset.UtcNow,
            35.6892,
            51.3890,
            speedKph: 42,
            headingDegrees: 87,
            ignitionOn: true);

    private sealed class InMemoryLiveTrackingRepository(IEnumerable<LiveVehicleReadModel> vehicles)
        : ILiveTrackingRepository
    {
        private readonly List<LiveVehicleReadModel> vehicles = vehicles.ToList();

        public Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(LiveVehicleQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LiveVehicleReadModel>>(
                vehicles.Where(vehicle => vehicle.OrganizationId == query.OrganizationId).ToArray());

        public Task<LiveVehicleReadModel?> GetVehicleAsync(Guid organizationId, Guid vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.VehicleId == vehicleId));

        public Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(LiveVehicleTrailQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>([]);
    }

    private sealed class InMemoryGeofenceRepository(IEnumerable<Geofence> geofences)
        : IGeofenceRepository
    {
        private readonly List<Geofence> geofences = geofences.ToList();

        public Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
        {
            geofences.Add(geofence);
            return Task.CompletedTask;
        }

        public Task<Geofence?> GetByIdAsync(
            OrganizationId organizationId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(geofences.SingleOrDefault(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Id == geofenceId));

        public Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Geofence>>(
                geofences.Where(geofence => geofence.OrganizationId == organizationId && !geofence.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class CapturingGroupManager : IGroupManager
    {
        public List<GroupEntry> Added { get; } = [];

        public List<GroupEntry> Removed { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            Added.Add(new GroupEntry(connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            Removed.Add(new GroupEntry(connectionId, groupName));
            return Task.CompletedTask;
        }
    }

    private sealed record GroupEntry(string ConnectionId, string GroupName);

    private sealed class CapturingHubContext : IHubContext<LiveTrackingHub>
    {
        public CapturingHubContext()
        {
            ClientProxy = new CapturingClientProxy();
            Clients = new CapturingHubClients(ClientProxy);
            Groups = new CapturingGroupManager();
        }

        public CapturingClientProxy ClientProxy { get; }

        public IHubClients Clients { get; }

        public IGroupManager Groups { get; }
    }

    private sealed class CapturingHubClients(CapturingClientProxy clientProxy) : IHubClients
    {
        public IClientProxy All => clientProxy;

        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => clientProxy;

        public IClientProxy Client(string connectionId) => clientProxy;

        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => clientProxy;

        public IClientProxy Group(string groupName) => clientProxy;

        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => clientProxy;

        public IClientProxy Groups(IReadOnlyList<string> groupNames)
        {
            clientProxy.Groups = groupNames.ToArray();
            return clientProxy;
        }

        public IClientProxy User(string userId) => clientProxy;

        public IClientProxy Users(IReadOnlyList<string> userIds) => clientProxy;
    }

    private sealed class CapturingClientProxy : IClientProxy
    {
        public IReadOnlyCollection<string> Groups { get; set; } = [];

        public string? Method { get; private set; }

        public IReadOnlyList<object?> Arguments { get; private set; } = [];

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            Method = method;
            Arguments = args;
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingOperationalTelemetryMetrics : IOperationalTelemetryMetrics
    {
        public TelemetryLatencySample? LastSample { get; private set; }

        public void RecordHttpTelemetryIngestion(TelemetryIngestionOutcomeSample sample)
        {
        }

        public void RecordLiveTelemetryPublished(TelemetryLatencySample sample)
        {
            LastSample = sample;
        }

        public void RecordTelemetryProcessingFailure(TelemetryProcessingFailureSample sample)
        {
        }

        public TelemetryIngestionOutcomeSnapshot GetIngestionSnapshot() =>
            TelemetryIngestionOutcomeSnapshot.Empty;

        public TelemetryProcessingFailureSnapshot GetProcessingFailureSnapshot() =>
            TelemetryProcessingFailureSnapshot.Empty;

        public TelemetryLatencySnapshot GetSnapshot() => TelemetryLatencySnapshot.Empty;
    }

    private sealed class TestHubCallerContext : HubCallerContext
    {
        public TestHubCallerContext(ClaimsPrincipal user, string connectionId)
        {
            User = user;
            ConnectionId = connectionId;
            UserIdentifier = user.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        public override string ConnectionId { get; }

        public override string? UserIdentifier { get; }

        public override ClaimsPrincipal User { get; }

        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

        public override IFeatureCollection Features { get; } = new FeatureCollection();

        public override CancellationToken ConnectionAborted { get; } = CancellationToken.None;

        public override void Abort()
        {
        }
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

            var principal = NewPrincipal(
                Guid.Parse(organizationId.ToString()),
                Guid.Parse(userId.ToString()));
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
