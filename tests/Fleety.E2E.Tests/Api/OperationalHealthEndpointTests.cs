using System.Net;
using System.Net.Http.Json;
using Fleety.Web.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fleety.E2E.Tests.Api;

public sealed class OperationalHealthEndpointTests
{
    [Fact]
    public async Task Live_ReturnsHealthyWithoutAuthentication()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetFromJsonAsync<OperationalHealthResponse>("/health/live");

        Assert.NotNull(response);
        Assert.Equal(OperationalHealthStatuses.Healthy, response.Status);
        Assert.Equal("live", response.Mode);
        Assert.Empty(response.Checks);
    }

    [Fact]
    public async Task Ready_ReturnsHealthyWhenDependenciesAreHealthy()
    {
        await using var app = CreateApp(
            new OperationalHealthCheckDto(
                "postgres",
                OperationalHealthStatuses.Healthy,
                "PostgreSQL connection",
                1.25,
                null));
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadFromJsonAsync<OperationalHealthResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(OperationalHealthStatuses.Healthy, body.Status);
        Assert.Equal("ready", body.Mode);
        Assert.Collection(
            body.Checks,
            check =>
            {
                Assert.Equal("postgres", check.Name);
                Assert.Equal(OperationalHealthStatuses.Healthy, check.Status);
                Assert.Null(check.Error);
            });
    }

    [Fact]
    public async Task Ready_ReturnsServiceUnavailableWhenDependencyFails()
    {
        await using var app = CreateApp(
            new OperationalHealthCheckDto(
                "postgres",
                OperationalHealthStatuses.Unhealthy,
                "PostgreSQL connection",
                2.5,
                "Database connection failed."));
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadFromJsonAsync<OperationalHealthResponse>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(OperationalHealthStatuses.Unhealthy, body.Status);
        Assert.Collection(
            body.Checks,
            check =>
            {
                Assert.Equal("postgres", check.Name);
                Assert.Equal(OperationalHealthStatuses.Unhealthy, check.Status);
                Assert.Equal("Database connection failed.", check.Error);
            });
    }

    private static WebApplicationFactory<Program> CreateApp(params OperationalHealthCheckDto[] checks)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IOperationalHealthProbe>();
                    services.AddSingleton<IOperationalHealthProbe>(new FakeOperationalHealthProbe(checks));
                });
            });
    }

    private sealed class FakeOperationalHealthProbe(IReadOnlyCollection<OperationalHealthCheckDto> checks)
        : IOperationalHealthProbe
    {
        public Task<IReadOnlyCollection<OperationalHealthCheckDto>> CheckReadinessAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult(checks);
    }
}
