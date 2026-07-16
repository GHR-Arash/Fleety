using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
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

public sealed class DriversEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/drivers");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task List_ReturnsOnlyCurrentOrganizationNonArchivedDrivers()
    {
        var organizationId = OrganizationId.New();
        var archived = new Driver(DriverId.New(), organizationId, "Archived");
        archived.Archive();
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(new Driver(DriverId.New(), organizationId, "Active"));
        repository.Drivers.Add(archived);
        repository.Drivers.Add(new Driver(DriverId.New(), OrganizationId.New(), "Other"));
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var drivers = await client.GetFromJsonAsync<DriverDto[]>("/api/drivers");

        var driver = Assert.Single(drivers!);
        Assert.Equal("Active", driver.DisplayName);
        Assert.Equal(organizationId.Value, driver.OrganizationId);
    }

    [Fact]
    public async Task Create_CreatesDriverForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryDriverRepository();
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/drivers",
            new CreateDriverRequest(
                "Jane Driver",
                "jane@example.com",
                "555-0100",
                "LIC-1",
                new DateOnly(2028, 1, 1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var driver = await response.Content.ReadFromJsonAsync<DriverDto>();
        Assert.Equal(organizationId.Value, driver!.OrganizationId);
        Assert.Equal("Jane Driver", driver.DisplayName);
        Assert.Single(repository.Drivers);
    }

    [Fact]
    public async Task Archive_RemovesDriverFromActiveList()
    {
        var organizationId = OrganizationId.New();
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(driver);
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var archiveResponse = await client.DeleteAsync($"/api/drivers/{driver.Id.Value}");
        var list = await client.GetFromJsonAsync<DriverDto[]>("/api/drivers");

        Assert.Equal(HttpStatusCode.OK, archiveResponse.StatusCode);
        Assert.Empty(list!);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryDriverRepository repository)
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

                    services.RemoveAll<IDriverRepository>();
                    services.AddSingleton<IDriverRepository>(repository);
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

    private sealed class InMemoryDriverRepository : IDriverRepository
    {
        public List<Driver> Drivers { get; } = [];

        public Task AddAsync(Driver driver, CancellationToken cancellationToken)
        {
            Drivers.Add(driver);
            return Task.CompletedTask;
        }

        public Task<Driver?> GetByIdAsync(
            OrganizationId organizationId,
            DriverId driverId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Drivers.SingleOrDefault(driver =>
                driver.OrganizationId == organizationId
                && driver.Id == driverId));
        }

        public Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Driver>>(
                Drivers
                    .Where(driver => driver.OrganizationId == organizationId && !driver.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
