using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Dashboard;
using Fleety.Application.Fleet;
using Fleety.Application.Identity;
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

public sealed class DashboardEndpointTests
{
    [Fact]
    public async Task Summary_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/dashboard/summary");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Summary_ReturnsDashboardSummary()
    {
        var organizationId = OrganizationId.New();
        var groupId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryDashboardSummaryRepository());
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [groupId]);

        var result = await client.GetFromJsonAsync<DashboardSummaryDto>(
            $"/api/dashboard/summary?vehicleGroupId={groupId}");

        Assert.NotNull(result);
        Assert.Equal("vehicles", result.Metrics.Single().Key);
        Assert.Equal(3, result.Metrics.Single().Value);
    }

    [Fact]
    public async Task Summary_DateOnlyFiltersResolveBeforeQueryingRepository()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryDashboardSummaryRepository();
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        _ = await client.GetFromJsonAsync<DashboardSummaryDto>(
            "/api/dashboard/summary?fromDate=2026-07-18&toDate=2026-07-18");

        Assert.NotNull(repository.LastQuery);
        Assert.Equal(new DateTimeOffset(2026, 7, 18, 0, 0, 0, TimeSpan.Zero), repository.LastQuery.From);
        Assert.Equal(new DateTimeOffset(2026, 7, 18, 23, 59, 59, 999, TimeSpan.Zero).AddTicks(9999), repository.LastQuery.To);
    }


    [Fact]
    public async Task Summary_ReturnsNotFoundForRestrictedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryDashboardSummaryRepository());
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        using var response = await client.GetAsync($"/api/dashboard/summary?vehicleGroupId={blockedGroupId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryDashboardSummaryRepository repository)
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

                    services.RemoveAll<IDashboardSummaryRepository>();
                    services.RemoveAll<IOrganizationSettingsRepository>();
                    services.RemoveAll<IMaintenancePlanRepository>();
                    services.RemoveAll<IMaintenanceRecordRepository>();
                    services.RemoveAll<IVehicleRepository>();
                    services.AddSingleton<IDashboardSummaryRepository>(repository);
                    services.AddSingleton<IOrganizationSettingsRepository>(
                        new InMemoryOrganizationSettingsRepository(TimeZoneInfo.Utc.Id));
                    services.AddSingleton<IMaintenancePlanRepository>(new EmptyMaintenancePlanRepository());
                    services.AddSingleton<IMaintenanceRecordRepository>(new EmptyMaintenanceRecordRepository());
                    services.AddSingleton<IVehicleRepository>(new EmptyVehicleRepository());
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

    private sealed class InMemoryDashboardSummaryRepository : IDashboardSummaryRepository
    {
        public DashboardSummaryQuery? LastQuery { get; private set; }

        public Task<DashboardSummaryDto> GetSummaryAsync(
            DashboardSummaryQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            return Task.FromResult(new DashboardSummaryDto(
                query.From ?? query.EvaluatedAt,
                query.To ?? query.EvaluatedAt,
                [new DashboardMetricDto("vehicles", "Vehicles", 3, "count", "/live")],
                [],
                new DashboardTripSummaryDto(0, 0, 0, 0, "/trips"),
                new DashboardAlertSummaryDto(0, 0, 0, "/alerts"),
                new DashboardMaintenanceSummaryDto(0, 0, "/maintenance")));
        }
    }

    private sealed class InMemoryOrganizationSettingsRepository(string timezone)
        : IOrganizationSettingsRepository
    {
        public Task<OrganizationSettingsDto?> GetAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, "Test", timezone));

        public Task<OrganizationSettingsDto?> UpdateAsync(
            OrganizationId organizationId,
            string name,
            string defaultTimezone,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, name, defaultTimezone));
    }

    private sealed class EmptyMaintenancePlanRepository : IMaintenancePlanRepository
    {
        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult<MaintenancePlan?>(null);

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class EmptyMaintenanceRecordRepository : IMaintenanceRecordRepository
    {
        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult<MaintenanceRecord?>(null);

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class EmptyVehicleRepository : IVehicleRepository
    {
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
            Task.FromResult<Vehicle?>(null);

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
