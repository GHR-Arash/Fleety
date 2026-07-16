using System.Net;
using System.Net.Http.Json;
using Fleety.Application.Authorization;
using Fleety.Web.Development;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fleety.E2E.Tests.Development;

public sealed class DevelopmentEndpointsTests
{
    [Fact]
    public async Task Bootstrap_ReturnsSeedInformationWithoutPassword()
    {
        await using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IDevelopmentBootstrapService>();
                    services.AddSingleton<IDevelopmentBootstrapService>(new FakeDevelopmentBootstrapService());
                });
            });
        using var client = app.CreateClient();

        using var response = await client.PostAsync("/dev/bootstrap", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("admin@fleety.local", body);
        Assert.Contains(FleetyRoles.OrganizationAdministrator, body);
        Assert.DoesNotContain("LocalDev123!", body);
    }

    [Fact]
    public async Task DevelopmentEndpoints_RejectBootstrapOutsideDevelopmentHost()
    {
        await using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(WebHostDefaults.EnvironmentKey, "Production");
                builder.UseEnvironment("Production");
            });
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var bootstrapResponse = await client.PostAsync("/dev/bootstrap", content: null);
        using var signInResponse = await client.GetAsync("/dev/sign-in");

        Assert.False(bootstrapResponse.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, signInResponse.StatusCode);
    }

    private sealed class FakeDevelopmentBootstrapService : IDevelopmentBootstrapService
    {
        public Task<DevelopmentBootstrapResult> BootstrapAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new DevelopmentBootstrapResult(
                Guid.NewGuid(),
                "Fleety Local",
                Guid.NewGuid(),
                "admin@fleety.local",
                [FleetyRoles.OrganizationAdministrator]));
        }
    }
}
