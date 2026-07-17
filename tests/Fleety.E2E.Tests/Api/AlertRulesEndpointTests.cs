using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Alerts;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class AlertRulesEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/alert-rules");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task CreateListUpdateAndStatus_ManageAlertRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        var repository = new InMemoryAlertRuleRepository();
        await using var app = CreateAuthenticatedApp(
            repository,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var createdResponse = await client.PostAsJsonAsync(
            "/api/alert-rules",
            NewCreateRequest([group.Id.Value]));
        var created = await createdResponse.Content.ReadFromJsonAsync<AlertRuleDto>();
        var listed = await client.GetFromJsonAsync<AlertRuleDto[]>("/api/alert-rules");
        using var updatedResponse = await client.PatchAsJsonAsync(
            $"/api/alert-rules/{created!.Id}",
            new
            {
                Name = "Yard crossings",
                RuleType = AlertRuleTypes.GeofenceEvent,
                Severity = AlertSeverities.High,
                GeofenceEventMode = AlertRuleGeofenceEventModes.Entered,
                SpeedThresholdKph = (double?)null,
                IdleThresholdSeconds = (int?)null,
                OfflineThresholdSeconds = (int?)null,
                SuppressionWindowSeconds = 600,
                VehicleGroupIds = new[] { group.Id.Value }
            });
        var updated = await updatedResponse.Content.ReadFromJsonAsync<AlertRuleDto>();
        using var statusResponse = await client.PatchAsJsonAsync(
            $"/api/alert-rules/{created.Id}/status",
            new { Status = AlertRuleStatuses.Inactive });
        var status = await statusResponse.Content.ReadFromJsonAsync<AlertRuleDto>();

        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        Assert.Equal(created.Id, Assert.Single(listed!).Id);
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);
        Assert.Equal("Yard crossings", updated!.Name);
        Assert.Equal(AlertSeverities.High, updated.Severity);
        Assert.Equal(AlertRuleGeofenceEventModes.Entered, updated.GeofenceEventMode);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.Equal(AlertRuleStatuses.Inactive, status!.Status);
        Assert.Single(repository.AlertRules);
    }

    [Fact]
    public async Task Create_CreatesOverspeedRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        await using var app = CreateAuthenticatedApp(
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/alert-rules",
            new CreateAlertRuleRequest(
                "High speed",
                AlertRuleTypes.Overspeed,
                AlertSeverities.High,
                AlertRuleGeofenceEventModes.EnteredOrExited,
                95,
                null,
                null,
                300,
                [group.Id.Value]));
        var created = await response.Content.ReadFromJsonAsync<AlertRuleDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(AlertRuleTypes.Overspeed, created!.RuleType);
        Assert.Equal(95, created.SpeedThresholdKph);
    }

    [Fact]
    public async Task Create_CreatesIdleRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        await using var app = CreateAuthenticatedApp(
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/alert-rules",
            new CreateAlertRuleRequest(
                "Long idle",
                AlertRuleTypes.Idle,
                AlertSeverities.Medium,
                AlertRuleGeofenceEventModes.EnteredOrExited,
                null,
                900,
                null,
                300,
                [group.Id.Value]));
        var created = await response.Content.ReadFromJsonAsync<AlertRuleDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(AlertRuleTypes.Idle, created!.RuleType);
        Assert.Equal(900, created.IdleThresholdSeconds);
    }

    [Fact]
    public async Task Create_CreatesOfflineRule()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Dispatch");
        await using var app = CreateAuthenticatedApp(
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/alert-rules",
            new CreateAlertRuleRequest(
                "Vehicle offline",
                AlertRuleTypes.Offline,
                AlertSeverities.High,
                AlertRuleGeofenceEventModes.EnteredOrExited,
                null,
                null,
                1800,
                300,
                [group.Id.Value]));
        var created = await response.Content.ReadFromJsonAsync<AlertRuleDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(AlertRuleTypes.Offline, created!.RuleType);
        Assert.Equal(1800, created.OfflineThresholdSeconds);
    }

    [Fact]
    public async Task Create_ReturnsNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = VehicleGroupId.New();
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        await using var app = CreateAuthenticatedApp(
            new InMemoryAlertRuleRepository(),
            new InMemoryVehicleGroupRepository([blockedGroup]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId.Value]);

        using var response = await client.PostAsJsonAsync(
            "/api/alert-rules",
            NewCreateRequest([blockedGroup.Id.Value]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static CreateAlertRuleRequest NewCreateRequest(IReadOnlyCollection<Guid> vehicleGroupIds) =>
        new(
            "Depot crossings",
            AlertRuleTypes.GeofenceEvent,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            null,
            null,
            null,
            300,
            vehicleGroupIds);

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryAlertRuleRepository alertRules,
        InMemoryVehicleGroupRepository vehicleGroups)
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

                    services.RemoveAll<IAlertRuleRepository>();
                    services.RemoveAll<IVehicleGroupRepository>();
                    services.AddSingleton<IAlertRuleRepository>(alertRules);
                    services.AddSingleton<IVehicleGroupRepository>(vehicleGroups);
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

    private sealed class InMemoryAlertRuleRepository(IEnumerable<AlertRule>? alertRules = null) : IAlertRuleRepository
    {
        public List<AlertRule> AlertRules { get; } = alertRules?.ToList() ?? [];

        public Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken)
        {
            AlertRules.Add(alertRule);
            return Task.CompletedTask;
        }

        public Task<AlertRule?> GetByIdAsync(OrganizationId organizationId, AlertRuleId alertRuleId, CancellationToken cancellationToken) =>
            Task.FromResult(AlertRules.SingleOrDefault(rule => rule.OrganizationId == organizationId && rule.Id == alertRuleId));

        public Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule => rule.OrganizationId == organizationId && !rule.IsArchived)
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.GeofenceEvent
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Overspeed
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Idle
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(AlertRules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Offline
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> vehicleGroups) : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> vehicleGroups = vehicleGroups.ToList();

        public Task<bool> ExistsByNameAsync(OrganizationId organizationId, string name, VehicleGroupId? excludedVehicleGroupId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(OrganizationId organizationId, VehicleGroupId vehicleGroupId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicleGroups.SingleOrDefault(group =>
                group.OrganizationId == organizationId && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(vehicleGroups
                .Where(group => group.OrganizationId == organizationId)
                .ToArray());

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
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

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationScheme));
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
