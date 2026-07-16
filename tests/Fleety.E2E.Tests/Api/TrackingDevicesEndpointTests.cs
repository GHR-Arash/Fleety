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

public sealed class TrackingDevicesEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/devices");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Create_ReturnsOneTimeSecretAndListOmitsIt()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryTrackingDeviceRepository();
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var createResponse = await client.PostAsJsonAsync(
            "/api/devices",
            new CreateTrackingDeviceRequest("device-1", "HttpJson"));
        var createBody = await createResponse.Content.ReadAsStringAsync();
        var listBody = await client.GetStringAsync("/api/devices");

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Contains("plain-secret-1", createBody);
        Assert.DoesNotContain("plain-secret-1", listBody);
        Assert.DoesNotContain("hash:plain-secret-1", listBody);
    }

    [Fact]
    public async Task Create_RejectsDuplicateActiveExternalDeviceId()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "device-1",
            "HttpJson",
            "hash"));
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/devices",
            new CreateTrackingDeviceRequest("DEVICE-1", "HttpJson"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RotateSecret_ReturnsNewSecretAndDetailOmitsIt()
    {
        var organizationId = OrganizationId.New();
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "device-1",
            "HttpJson",
            "old-hash");
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(device);
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var rotateResponse = await client.PostAsync(
            $"/api/devices/{device.Id.Value}/rotate-secret",
            content: null);
        var rotateBody = await rotateResponse.Content.ReadAsStringAsync();
        var detailBody = await client.GetStringAsync($"/api/devices/{device.Id.Value}");

        Assert.Equal(HttpStatusCode.OK, rotateResponse.StatusCode);
        Assert.Contains("plain-secret-1", rotateBody);
        Assert.DoesNotContain("plain-secret-1", detailBody);
        Assert.DoesNotContain("hash:plain-secret-1", detailBody);
    }

    [Fact]
    public async Task List_ReturnsOnlyCurrentOrganizationNonArchivedDevices()
    {
        var organizationId = OrganizationId.New();
        var archived = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "archived",
            "HttpJson",
            "hash");
        archived.Archive();
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "active",
            "HttpJson",
            "hash"));
        repository.Devices.Add(archived);
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "other",
            "HttpJson",
            "hash"));
        await using var app = CreateAuthenticatedApp(repository);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var devices = await client.GetFromJsonAsync<TrackingDeviceDto[]>("/api/devices");

        var device = Assert.Single(devices!);
        Assert.Equal("active", device.ExternalDeviceId);
        Assert.Equal(organizationId.Value, device.OrganizationId);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryTrackingDeviceRepository repository)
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

                    services.RemoveAll<ITrackingDeviceRepository>();
                    services.RemoveAll<ITrackingDeviceSecretService>();
                    services.AddSingleton<ITrackingDeviceRepository>(repository);
                    services.AddSingleton<ITrackingDeviceSecretService>(new FakeSecretService());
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

    private sealed class FakeSecretService : ITrackingDeviceSecretService
    {
        private int counter;

        public string GenerateSecret()
        {
            counter++;
            return $"plain-secret-{counter}";
        }

        public string HashSecret(string plaintextSecret) => $"hash:{plaintextSecret}";

        public bool VerifySecret(string plaintextSecret, string secretHash) =>
            secretHash == HashSecret(plaintextSecret);
    }

    private sealed class InMemoryTrackingDeviceRepository : ITrackingDeviceRepository
    {
        public List<TrackingDevice> Devices { get; } = [];

        public Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
        {
            Devices.Add(device);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActiveExternalDeviceIdAsync(
            OrganizationId organizationId,
            string externalDeviceId,
            TrackingDeviceId? excludedDeviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Devices.Any(device =>
                device.OrganizationId == organizationId
                && device.Status == TrackingDeviceStatuses.Active
                && device.Id != excludedDeviceId
                && string.Equals(device.ExternalDeviceId, externalDeviceId, StringComparison.OrdinalIgnoreCase)));
        }

        public Task<TrackingDevice?> GetByIdAsync(
            OrganizationId organizationId,
            TrackingDeviceId deviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Devices.SingleOrDefault(device =>
                device.OrganizationId == organizationId
                && device.Id == deviceId));
        }

        public Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
            string externalDeviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                Devices
                    .Where(device => string.Equals(
                        device.ExternalDeviceId,
                        externalDeviceId,
                        StringComparison.OrdinalIgnoreCase))
                    .ToArray());
        }

        public Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                Devices
                    .Where(device => device.OrganizationId == organizationId && !device.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
