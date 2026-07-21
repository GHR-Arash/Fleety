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
    public async Task TelemetryIngestion_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/operations/telemetry-ingestion");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task TelemetryProcessing_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/operations/telemetry-processing");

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

    [Fact]
    public async Task TelemetryIngestion_ReturnsCurrentSnapshot()
    {
        var snapshot = new TelemetryIngestionOutcomeSnapshot(
            14,
            AcceptedCount: 8,
            BadRequestCount: 2,
            UnauthorizedCount: 1,
            ForbiddenCount: 1,
            ConflictCount: 1,
            UnprocessableCount: 1,
            RateLimitedCount: 0,
            ProblemCount: 0,
            LastStatus: "Conflict",
            LastOccurredAt: DateTimeOffset.Parse("2026-07-19T08:00:03Z"));
        await using var app = CreateAuthenticatedApp(new FakeOperationalTelemetryMetrics(
            TelemetryLatencySnapshot.Empty,
            snapshot));
        using var client = app.CreateClient();
        AddAuthHeaders(client);

        var result = await client.GetFromJsonAsync<TelemetryIngestionOutcomeSnapshot>(
            "/api/operations/telemetry-ingestion");

        Assert.NotNull(result);
        Assert.Equal(14, result.TotalCount);
        Assert.Equal(8, result.AcceptedCount);
        Assert.Equal(2, result.BadRequestCount);
        Assert.Equal(1, result.ConflictCount);
        Assert.Equal("Conflict", result.LastStatus);
    }

    [Fact]
    public async Task TelemetryProcessing_ReturnsCurrentSnapshot()
    {
        var snapshot = new TelemetryProcessingFailureSnapshot(
            3,
            [
                new TelemetryProcessingFailureStageSnapshot("TripProcessing", 2),
                new TelemetryProcessingFailureStageSnapshot("LiveTrackingPublishing", 1)
            ],
            LastStage: "LiveTrackingPublishing",
            LastExceptionType: "InvalidOperationException",
            LastMessage: "hub failed",
            LastOccurredAt: DateTimeOffset.Parse("2026-07-19T08:00:04Z"));
        await using var app = CreateAuthenticatedApp(new FakeOperationalTelemetryMetrics(
            TelemetryLatencySnapshot.Empty,
            processingFailureSnapshot: snapshot));
        using var client = app.CreateClient();
        AddAuthHeaders(client);

        var result = await client.GetFromJsonAsync<TelemetryProcessingFailureSnapshot>(
            "/api/operations/telemetry-processing");

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalFailureCount);
        Assert.Equal("LiveTrackingPublishing", result.LastStage);
        Assert.Equal("InvalidOperationException", result.LastExceptionType);
        Assert.Contains(result.Stages, stage => stage.Stage == "TripProcessing" && stage.Count == 2);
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

    private sealed class FakeOperationalTelemetryMetrics(
        TelemetryLatencySnapshot latencySnapshot,
        TelemetryIngestionOutcomeSnapshot? ingestionSnapshot = null,
        TelemetryProcessingFailureSnapshot? processingFailureSnapshot = null)
        : IOperationalTelemetryMetrics
    {
        public void RecordHttpTelemetryIngestion(TelemetryIngestionOutcomeSample sample)
        {
        }

        public void RecordLiveTelemetryPublished(TelemetryLatencySample sample)
        {
        }

        public void RecordTelemetryProcessingFailure(TelemetryProcessingFailureSample sample)
        {
        }

        public TelemetryIngestionOutcomeSnapshot GetIngestionSnapshot() =>
            ingestionSnapshot ?? TelemetryIngestionOutcomeSnapshot.Empty;

        public TelemetryProcessingFailureSnapshot GetProcessingFailureSnapshot() =>
            processingFailureSnapshot ?? TelemetryProcessingFailureSnapshot.Empty;

        public TelemetryLatencySnapshot GetSnapshot() => latencySnapshot;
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
