using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Maintenance;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class MaintenancePlansEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/maintenance-plans");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task CreateListUpdateAndStatus_ManageMaintenancePlan()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        var repository = new InMemoryMaintenancePlanRepository();
        await using var app = CreateAuthenticatedApp(
            repository,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var createdResponse = await client.PostAsJsonAsync(
            "/api/maintenance-plans",
            NewCreateRequest([group.Id.Value]));
        var created = await createdResponse.Content.ReadFromJsonAsync<MaintenancePlanDto>();
        var listed = await client.GetFromJsonAsync<MaintenancePlanDto[]>("/api/maintenance-plans");
        var fetched = await client.GetFromJsonAsync<MaintenancePlanDto>($"/api/maintenance-plans/{created!.Id}");
        using var updatedResponse = await client.PatchAsJsonAsync(
            $"/api/maintenance-plans/{created.Id}",
            new
            {
                Name = "Annual inspection",
                Description = "Safety inspection",
                IntervalDays = 365,
                IntervalOdometerMeters = (decimal?)null,
                IntervalEngineHours = (decimal?)null,
                VehicleGroupIds = new[] { group.Id.Value }
            });
        var updated = await updatedResponse.Content.ReadFromJsonAsync<MaintenancePlanDto>();
        using var statusResponse = await client.PatchAsJsonAsync(
            $"/api/maintenance-plans/{created.Id}/status",
            new { Status = MaintenancePlanStatuses.Inactive });
        var status = await statusResponse.Content.ReadFromJsonAsync<MaintenancePlanDto>();

        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        Assert.Equal($"/api/maintenance-plans/{created.Id}", createdResponse.Headers.Location?.OriginalString);
        Assert.Equal(created.Id, Assert.Single(listed!).Id);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);
        Assert.Equal("Annual inspection", updated!.Name);
        Assert.Equal(365, updated.IntervalDays);
        Assert.Null(updated.IntervalOdometerMeters);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.Equal(MaintenancePlanStatuses.Inactive, status!.Status);
        Assert.Single(repository.MaintenancePlans);
    }

    [Fact]
    public async Task Create_ReturnsBadRequestWhenNoTriggerIsConfigured()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "Maintenance");
        await using var app = CreateAuthenticatedApp(
            new InMemoryMaintenancePlanRepository(),
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/maintenance-plans",
            new CreateMaintenancePlanRequest(
                "Incomplete",
                null,
                null,
                null,
                null,
                [group.Id.Value]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = VehicleGroupId.New();
        var blockedGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Blocked");
        await using var app = CreateAuthenticatedApp(
            new InMemoryMaintenancePlanRepository(),
            new InMemoryVehicleGroupRepository([blockedGroup]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId.Value]);

        using var response = await client.PostAsJsonAsync(
            "/api/maintenance-plans",
            NewCreateRequest([blockedGroup.Id.Value]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static CreateMaintenancePlanRequest NewCreateRequest(IReadOnlyCollection<Guid> vehicleGroupIds) =>
        new(
            "Oil service",
            "Engine oil and filters",
            180,
            10_000,
            250,
            vehicleGroupIds);

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryMaintenancePlanRepository maintenancePlans,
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

                    services.RemoveAll<IMaintenancePlanRepository>();
                    services.RemoveAll<IVehicleGroupRepository>();
                    services.AddSingleton<IMaintenancePlanRepository>(maintenancePlans);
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

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan>? maintenancePlans = null)
        : IMaintenancePlanRepository
    {
        public List<MaintenancePlan> MaintenancePlans { get; } = maintenancePlans?.ToList() ?? [];

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken)
        {
            MaintenancePlans.Add(maintenancePlan);
            return Task.CompletedTask;
        }

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(MaintenancePlans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(MaintenancePlans
                .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> vehicleGroups) : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> vehicleGroups = vehicleGroups.ToList();

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicleGroups.SingleOrDefault(group =>
                group.OrganizationId == organizationId && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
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
                new(ClaimTypes.Role, FleetyRoles.MaintenanceManager)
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
