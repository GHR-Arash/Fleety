using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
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

public sealed class GeofencesEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/geofences");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsOnlyCurrentOrganizationNonArchivedGeofences()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var visible = NewGeofence(organizationId, group.Id, "Depot");
        var archived = NewGeofence(organizationId, group.Id, "Archived");
        archived.Archive();
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.AddRange(
        [
            visible,
            archived,
            NewGeofence(OrganizationId.New(), VehicleGroupId.New(), "Other")
        ]);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var results = await client.GetFromJsonAsync<GeofenceDto[]>("/api/geofences");

        var result = Assert.Single(results!);
        Assert.Equal(visible.Id.Value, result.Id);
        Assert.Equal("Depot", result.Name);
    }

    [Fact]
    public async Task Create_RejectsVehicleGroupFromAnotherOrganization()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = NewGroup(OrganizationId.New());
        await using var app = CreateAuthenticatedApp(
            new InMemoryGeofenceRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/geofences",
            NewCreateRequest([otherGroup.Id.Value]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsCreatedGeofence()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofences = new InMemoryGeofenceRepository();
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/geofences",
            NewCreateRequest([group.Id.Value]));
        var created = await response.Content.ReadFromJsonAsync<GeofenceDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Depot", created!.Name);
        Assert.Equal(organizationId.Value, created.OrganizationId);
        Assert.Equal(group.Id.Value, Assert.Single(created.VehicleGroupIds));
        Assert.Single(geofences.Geofences);
    }

    [Fact]
    public async Task CreatePolygon_ReturnsCreatedPolygonGeofence()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofences = new InMemoryGeofenceRepository();
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/geofences/polygon",
            NewCreatePolygonRequest([group.Id.Value]));
        var created = await response.Content.ReadFromJsonAsync<GeofenceDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Depot Polygon", created!.Name);
        Assert.Equal(GeofenceShapeTypes.Polygon, created.ShapeType);
        Assert.Null(created.CenterLatitude);
        Assert.Equal(4, created.PolygonVertices.Count);
        Assert.Single(geofences.Geofences);
    }

    [Fact]
    public async Task CreatePolygon_RejectsVehicleGroupFromAnotherOrganization()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = NewGroup(OrganizationId.New());
        await using var app = CreateAuthenticatedApp(
            new InMemoryGeofenceRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/geofences/polygon",
            NewCreatePolygonRequest([otherGroup.Id.Value]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_RejectsCrossOrganizationGeofence()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var otherGeofence = NewGeofence(OrganizationId.New(), group.Id, "Other");
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.Add(otherGeofence);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PatchAsJsonAsync(
            $"/api/geofences/{otherGeofence.Id.Value}",
            new
            {
                Name = "Updated",
                Category = "Depot",
                CenterLatitude = 36,
                CenterLongitude = 52,
                RadiusMeters = 300,
                VehicleGroupIds = new[] { group.Id.Value }
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ChangesGeofenceDetails()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofence = NewGeofence(organizationId, group.Id, "Depot");
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.Add(geofence);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PatchAsJsonAsync(
            $"/api/geofences/{geofence.Id.Value}",
            new
            {
                Name = "Yard",
                Category = "Service",
                CenterLatitude = 36,
                CenterLongitude = 52,
                RadiusMeters = 300,
                VehicleGroupIds = new[] { group.Id.Value }
            });
        var updated = await response.Content.ReadFromJsonAsync<GeofenceDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Yard", updated!.Name);
        Assert.Equal("Service", updated.Category);
        Assert.Equal(300, updated.RadiusMeters);
    }

    [Fact]
    public async Task UpdatePolygon_ChangesGeofenceShapeAndVertices()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofence = NewGeofence(organizationId, group.Id, "Depot");
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.Add(geofence);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PatchAsJsonAsync(
            $"/api/geofences/{geofence.Id.Value}/polygon",
            new
            {
                Name = "Polygon Yard",
                Category = "Service",
                Vertices = SquareVertices(),
                VehicleGroupIds = new[] { group.Id.Value }
            });
        var updated = await response.Content.ReadFromJsonAsync<GeofenceDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Polygon Yard", updated!.Name);
        Assert.Equal(GeofenceShapeTypes.Polygon, updated.ShapeType);
        Assert.Null(updated.RadiusMeters);
        Assert.Equal(4, updated.PolygonVertices.Count);
    }

    [Fact]
    public async Task ChangeStatus_SupportsInactive()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofence = NewGeofence(organizationId, group.Id, "Depot");
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.Add(geofence);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PatchAsJsonAsync(
            $"/api/geofences/{geofence.Id.Value}/status",
            new { Status = GeofenceStatuses.Inactive });
        var updated = await response.Content.ReadFromJsonAsync<GeofenceDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(GeofenceStatuses.Inactive, updated!.Status);
    }

    [Fact]
    public async Task ChangeStatus_RejectsArchivedStatus()
    {
        var organizationId = OrganizationId.New();
        var group = NewGroup(organizationId);
        var geofence = NewGeofence(organizationId, group.Id, "Depot");
        var geofences = new InMemoryGeofenceRepository();
        geofences.Geofences.Add(geofence);
        await using var app = CreateAuthenticatedApp(
            geofences,
            new InMemoryVehicleGroupRepository([group]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PatchAsJsonAsync(
            $"/api/geofences/{geofence.Id.Value}/status",
            new { Status = GeofenceStatuses.Archived });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(GeofenceStatuses.Active, geofence.Status);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryGeofenceRepository geofences,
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

                    services.RemoveAll<IGeofenceRepository>();
                    services.RemoveAll<IVehicleGroupRepository>();
                    services.AddSingleton<IGeofenceRepository>(geofences);
                    services.AddSingleton<IVehicleGroupRepository>(vehicleGroups);
                });
            });
    }

    private static CreateGeofenceRequest NewCreateRequest(IReadOnlyCollection<Guid> groupIds) =>
        new(
            "Depot",
            "Depot",
            35.6892,
            51.3890,
            250,
            groupIds);

    private static CreatePolygonGeofenceRequest NewCreatePolygonRequest(IReadOnlyCollection<Guid> groupIds) =>
        new(
            "Depot Polygon",
            "Depot",
            SquareVertices(),
            groupIds);

    private static GeofencePolygonVertexDto[] SquareVertices() =>
    [
        new(0, 35.0, 51.0),
        new(1, 35.0, 51.1),
        new(2, 35.1, 51.1),
        new(3, 35.1, 51.0)
    ];

    private static VehicleGroup NewGroup(OrganizationId organizationId) =>
        new(VehicleGroupId.New(), organizationId, "North");

    private static Geofence NewGeofence(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        string name) =>
        new(
            GeofenceId.New(),
            organizationId,
            name,
            "Depot",
            35.6892,
            51.3890,
            250,
            [vehicleGroupId]);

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
            ], TestAuthHandler.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, TestAuthHandler.AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class InMemoryGeofenceRepository : IGeofenceRepository
    {
        public List<Geofence> Geofences { get; } = [];

        public Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
        {
            Geofences.Add(geofence);
            return Task.CompletedTask;
        }

        public Task<Geofence?> GetByIdAsync(
            OrganizationId organizationId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Geofences.SingleOrDefault(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Id == geofenceId));
        }

        public Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Geofence>>(
                Geofences
                    .Where(geofence => geofence.OrganizationId == organizationId && !geofence.IsArchived)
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
}
