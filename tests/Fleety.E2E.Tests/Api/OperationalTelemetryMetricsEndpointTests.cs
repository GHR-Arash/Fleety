using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Operations;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class OperationalTelemetryMetricsEndpointTests
{
    [Fact]
    public async Task TelemetryLatency_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/operations/telemetry-latency");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task TelemetryLatency_ReturnsCurrentSnapshot()
    {
        var snapshot = new TelemetryLatencySnapshot(
            12,
            DateTimeOffset.Parse("2026-07-19T08:00:00Z"),
            DateTimeOffset.Parse("2026-07-19T08:00:01Z"),
            DateTimeOffset.Parse("2026-07-19T08:00:02Z"),
            2000,
            1000,
            1500,
            2500);
        await using var app = CreateAuthenticatedApp(new FakeOperationalTelemetryMetrics(snapshot));
        using var client = app.CreateClient();
        AddAuthHeaders(client);

        var result = await client.GetFromJsonAsync<TelemetryLatencySnapshot>(
            "/api/operations/telemetry-latency");

        Assert.NotNull(result);
        Assert.Equal(12, result.PublishedTelemetryCount);
        Assert.Equal(2000, result.LastReceiveToPublishMilliseconds);
        Assert.Equal(1500, result.AverageReceiveToPublishMilliseconds);
        Assert.Equal(2500, result.MaxReceiveToPublishMilliseconds);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        IOperationalTelemetryMetrics metrics)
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

                    services.RemoveAll<IOperationalTelemetryMetrics>();
                    services.AddSingleton(metrics);
                });
            });
    }

    private static void AddAuthHeaders(HttpClient client)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());
    }

    private sealed class FakeOperationalTelemetryMetrics(TelemetryLatencySnapshot snapshot)
        : IOperationalTelemetryMetrics
    {
        public void RecordLiveTelemetryPublished(TelemetryLatencySample sample)
        {
        }

        public TelemetryLatencySnapshot GetSnapshot() => snapshot;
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

            var identity = new ClaimsIdentity(claims, AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
