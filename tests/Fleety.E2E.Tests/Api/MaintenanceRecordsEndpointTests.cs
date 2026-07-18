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

public sealed class MaintenanceRecordsEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/maintenance-records");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task CreateListCompleteAndCancel_ManageMaintenanceRecords()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [groupId]);
        var vehicle = NewVehicle(organizationId, groupId);
        var records = new InMemoryMaintenanceRecordRepository();
        await using var app = CreateAuthenticatedApp(
            records,
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var createdResponse = await client.PostAsJsonAsync(
            "/api/maintenance-records",
            new CreateMaintenanceRecordRequest(
                plan.Id.Value,
                vehicle.Id.Value,
                DateTimeOffset.UtcNow.AddDays(1),
                "Scheduled"));
        var created = await createdResponse.Content.ReadFromJsonAsync<MaintenanceRecordDto>();
        var listed = await client.GetFromJsonAsync<MaintenanceRecordDto[]>("/api/maintenance-records");
        var fetched = await client.GetFromJsonAsync<MaintenanceRecordDto>($"/api/maintenance-records/{created!.Id}");
        using var completeResponse = await client.PostAsJsonAsync(
            $"/api/maintenance-records/{created.Id}/complete",
            new
            {
                CompletedAt = DateTimeOffset.UtcNow,
                CompletedOdometerMeters = 125_000m,
                CompletedEngineHours = 450m,
                CostAmount = 800m,
                Notes = "Done"
            });
        var completed = await completeResponse.Content.ReadFromJsonAsync<MaintenanceRecordDto>();

        using var cancelledCreateResponse = await client.PostAsJsonAsync(
            "/api/maintenance-records",
            new CreateMaintenanceRecordRequest(
                plan.Id.Value,
                vehicle.Id.Value,
                DateTimeOffset.UtcNow.AddDays(2),
                null));
        var cancellable = await cancelledCreateResponse.Content.ReadFromJsonAsync<MaintenanceRecordDto>();
        using var cancelResponse = await client.PostAsJsonAsync(
            $"/api/maintenance-records/{cancellable!.Id}/cancel",
            new { Notes = "No parts" });
        var cancelled = await cancelResponse.Content.ReadFromJsonAsync<MaintenanceRecordDto>();

        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        Assert.Equal($"/api/maintenance-records/{created.Id}", createdResponse.Headers.Location?.OriginalString);
        Assert.Equal(created.Id, Assert.Single(listed!).Id);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        Assert.Equal(MaintenanceRecordStatuses.Completed, completed!.Status);
        Assert.Equal(135_000, plan.NextDueOdometerMeters);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        Assert.Equal(MaintenanceRecordStatuses.Cancelled, cancelled!.Status);
        Assert.Equal("No parts", cancelled.Notes);
    }

    [Fact]
    public async Task Create_ReturnsBadRequestWhenPlanDoesNotCoverVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var plan = NewPlan(organizationId, [VehicleGroupId.New()]);
        var vehicle = NewVehicle(organizationId, VehicleGroupId.New());
        await using var app = CreateAuthenticatedApp(
            new InMemoryMaintenanceRecordRepository(),
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/maintenance-records",
            new CreateMaintenanceRecordRequest(
                plan.Id.Value,
                vehicle.Id.Value,
                DateTimeOffset.UtcNow,
                null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GenerateDue_CreatesDueMaintenanceRecord()
    {
        var organizationId = OrganizationId.New();
        var groupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [groupId]);
        plan.AdvanceAfterCompletion(DateTimeOffset.UtcNow, 1000, null);
        var vehicle = NewVehicle(organizationId, groupId, odometer: 12_000);
        var records = new InMemoryMaintenanceRecordRepository();
        await using var app = CreateAuthenticatedApp(
            records,
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsync("/api/maintenance-records/generate-due", null);
        var result = await response.Content.ReadFromJsonAsync<MaintenanceDueGenerationResult>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, result!.CreatedCount);
        Assert.Equal(vehicle.Id, Assert.Single(records.MaintenanceRecords).VehicleId);
    }


    [Fact]
    public async Task DetailAndComplete_ReturnNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = VehicleGroupId.New();
        var blockedGroupId = VehicleGroupId.New();
        var plan = NewPlan(organizationId, [blockedGroupId]);
        var vehicle = NewVehicle(organizationId, blockedGroupId);
        var record = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            plan.Id,
            vehicle.Id,
            blockedGroupId,
            DateTimeOffset.UtcNow,
            null);
        await using var app = CreateAuthenticatedApp(
            new InMemoryMaintenanceRecordRepository([record]),
            new InMemoryMaintenancePlanRepository([plan]),
            new InMemoryVehicleRepository([vehicle]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId.Value]);

        using var detailResponse = await client.GetAsync($"/api/maintenance-records/{record.Id.Value}");
        using var completeResponse = await client.PostAsJsonAsync(
            $"/api/maintenance-records/{record.Id.Value}/complete",
            new
            {
                CompletedAt = DateTimeOffset.UtcNow,
                CompletedOdometerMeters = (decimal?)null,
                CompletedEngineHours = (decimal?)null,
                CostAmount = (decimal?)null,
                Notes = (string?)null
            });

        Assert.Equal(HttpStatusCode.NotFound, detailResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, completeResponse.StatusCode);
        Assert.Equal(MaintenanceRecordStatuses.Scheduled, record.Status);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryMaintenanceRecordRepository records,
        InMemoryMaintenancePlanRepository plans,
        InMemoryVehicleRepository vehicles)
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

                    services.RemoveAll<IMaintenanceRecordRepository>();
                    services.RemoveAll<IMaintenancePlanRepository>();
                    services.RemoveAll<IVehicleRepository>();
                    services.AddSingleton<IMaintenanceRecordRepository>(records);
                    services.AddSingleton<IMaintenancePlanRepository>(plans);
                    services.AddSingleton<IVehicleRepository>(vehicles);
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

    private static MaintenancePlan NewPlan(
        OrganizationId organizationId,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds) =>
        new(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            "Engine oil and filters",
            180,
            10_000,
            250,
            vehicleGroupIds);

    private static Vehicle NewVehicle(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        decimal? odometer = null,
        decimal? engineHours = null) =>
        new(
            VehicleId.New(),
            organizationId,
            vehicleGroupId,
            $"PLT-{Guid.NewGuid():N}",
            odometer: odometer,
            engineHours: engineHours);

    private sealed class InMemoryMaintenanceRecordRepository(IEnumerable<MaintenanceRecord>? records = null)
        : IMaintenanceRecordRepository
    {
        public List<MaintenanceRecord> MaintenanceRecords { get; } = records?.ToList() ?? [];

        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken)
        {
            MaintenanceRecords.Add(maintenanceRecord);
            return Task.CompletedTask;
        }

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(MaintenanceRecords.SingleOrDefault(record =>
                record.OrganizationId == organizationId && record.Id == maintenanceRecordId));

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>(MaintenanceRecords
                .Where(record => record.OrganizationId == organizationId)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan> plans)
        : IMaintenancePlanRepository
    {
        private readonly List<MaintenancePlan> plans = plans.ToList();

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(plans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(plans
                .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle> vehicles) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles.ToList();

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(vehicles
                .Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived)
                .ToArray());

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
