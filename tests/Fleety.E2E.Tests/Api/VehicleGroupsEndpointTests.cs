using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class VehicleGroupsEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/vehicle-groups");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task VehicleGroupsPage_RejectsAnonymousUser()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/vehicle-groups");

        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsOnlyCurrentOrganizationVehicleGroups()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryVehicleGroupRepository();
        repository.Groups.Add(new VehicleGroup(VehicleGroupId.New(), organizationId, "North"));
        repository.Groups.Add(new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), "South"));
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var groups = await client.GetFromJsonAsync<VehicleGroupDto[]>("/api/vehicle-groups");

        var group = Assert.Single(groups!);
        Assert.Equal("North", group.Name);
        Assert.Equal(organizationId.Value, group.OrganizationId);
    }

    [Fact]
    public async Task Create_CreatesVehicleGroupForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryVehicleGroupRepository();
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/vehicle-groups",
            new CreateVehicleGroupRequest("North", "Primary routes"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var group = await response.Content.ReadFromJsonAsync<VehicleGroupDto>();
        Assert.Equal(organizationId.Value, group!.OrganizationId);
        Assert.Equal("North", group.Name);
        Assert.Single(repository.Groups);
    }

    [Fact]
    public async Task Update_DoesNotUpdateCrossOrganizationVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = new VehicleGroup(
            VehicleGroupId.New(),
            OrganizationId.New(),
            "Other");
        var repository = new InMemoryVehicleGroupRepository();
        repository.Groups.Add(otherGroup);
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PutAsJsonAsync(
            $"/api/vehicle-groups/{otherGroup.Id.Value}",
            new { Name = "Updated", Description = (string?)null });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Other", otherGroup.Name);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryVehicleGroupRepository repository)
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

                    services.RemoveAll<IVehicleGroupRepository>();
                    services.AddSingleton<IVehicleGroupRepository>(repository);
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

    private sealed class InMemoryVehicleGroupRepository : IVehicleGroupRepository
    {
        public List<VehicleGroup> Groups { get; } = [];

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            Groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken)
        {
            var exists = Groups.Any(group =>
                group.OrganizationId == organizationId
                && group.Id != excludedVehicleGroupId
                && string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(exists);
        }

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));
        }

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                Groups.Where(group => group.OrganizationId == organizationId).ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
