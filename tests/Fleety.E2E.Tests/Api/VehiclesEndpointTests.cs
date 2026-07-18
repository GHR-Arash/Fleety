using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Auditing;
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

public sealed class VehiclesEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/vehicles");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsOnlyCurrentOrganizationActiveVehicles()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var archived = new Vehicle(VehicleId.New(), organizationId, group.Id, "ARCHIVED");
        archived.Archive();
        var vehicles = new InMemoryVehicleRepository();
        vehicles.Vehicles.Add(new Vehicle(VehicleId.New(), organizationId, group.Id, "ACTIVE"));
        vehicles.Vehicles.Add(archived);
        vehicles.Vehicles.Add(new Vehicle(VehicleId.New(), OrganizationId.New(), group.Id, "OTHER"));
        await using var app = CreateAuthenticatedApp(
            vehicles,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<VehicleDto[]>("/api/vehicles");

        var vehicle = Assert.Single(results!);
        Assert.Equal("ACTIVE", vehicle.PlateNumber);
        Assert.Equal(organizationId.Value, vehicle.OrganizationId);
    }

    [Fact]
    public async Task Create_RejectsVehicleGroupFromAnotherOrganization()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), "Other");
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/vehicles",
            new CreateVehicleRequest(
                otherGroup.Id.Value,
                "ABC-123",
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Archive_RemovesVehicleFromActiveList()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, group.Id, "ABC-123");
        var vehicles = new InMemoryVehicleRepository();
        vehicles.Vehicles.Add(vehicle);
        await using var app = CreateAuthenticatedApp(
            vehicles,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var archiveResponse = await client.DeleteAsync($"/api/vehicles/{vehicle.Id.Value}");
        var list = await client.GetFromJsonAsync<VehicleDto[]>("/api/vehicles");

        Assert.Equal(HttpStatusCode.OK, archiveResponse.StatusCode);
        Assert.Empty(list!);
    }

    [Fact]
    public async Task CreateAndArchive_WriteAuditRecords()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var vehicles = new InMemoryVehicleRepository();
        var audit = new CapturingAuditWriter();
        await using var app = CreateAuthenticatedApp(
            vehicles,
            new InMemoryVehicleGroupRepository([group]),
            audit);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var createResponse = await client.PostAsJsonAsync(
            "/api/vehicles",
            new CreateVehicleRequest(
                group.Id.Value,
                "ABC-123",
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null));
        var created = await createResponse.Content.ReadFromJsonAsync<VehicleDto>();
        using var archiveResponse = await client.DeleteAsync($"/api/vehicles/{created!.Id}");

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, archiveResponse.StatusCode);
        Assert.Contains(audit.Records, record => record.Action == AuditActions.VehicleCreated);
        Assert.Contains(audit.Records, record => record.Action == AuditActions.VehicleArchived);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryVehicleRepository vehicles,
        InMemoryVehicleGroupRepository vehicleGroups,
        IAuditWriter? auditWriter = null)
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

                    services.RemoveAll<IVehicleRepository>();
                    services.RemoveAll<IVehicleGroupRepository>();
                    services.RemoveAll<IMaintenanceRecordRepository>();
                    services.RemoveAll<IAuditWriter>();
                    services.AddSingleton<IVehicleRepository>(vehicles);
                    services.AddSingleton<IVehicleGroupRepository>(vehicleGroups);
                    services.AddSingleton<IMaintenanceRecordRepository>(new InMemoryMaintenanceRecordRepository());
                    services.AddSingleton(auditWriter ?? NullAuditWriter.Instance);
                });
            });
    }

    private static void AddAuthHeaders(HttpClient client, Guid organizationId)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());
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

            var identity = new ClaimsIdentity(
            [
                new Claim(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, FleetyRoles.OrganizationAdministrator)
            ], AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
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

    private sealed class InMemoryVehicleRepository : IVehicleRepository
    {
        public List<Vehicle> Vehicles { get; } = [];

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            Vehicles.Add(vehicle);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Vehicles.Any(vehicle =>
                vehicle.OrganizationId == organizationId
                && !vehicle.IsArchived
                && vehicle.Id != excludedVehicleId
                && string.Equals(vehicle.PlateNumber, plateNumber, StringComparison.OrdinalIgnoreCase)));
        }

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Id == vehicleId));
        }

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Vehicle>>(
                Vehicles
                    .Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> groups)
        : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> groups = groups.ToList();

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));
        }

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                groups.Where(group => group.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryMaintenanceRecordRepository : IMaintenanceRecordRepository
    {
        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken) =>
            Task.CompletedTask;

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
}
