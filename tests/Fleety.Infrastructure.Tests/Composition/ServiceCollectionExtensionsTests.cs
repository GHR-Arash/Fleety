using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Infrastructure.Composition;
using Fleety.Application.Fleet;
using Fleety.Application.LiveTracking;
using Fleety.Application.Reports;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fleety.Infrastructure.Tests.Composition;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFleetyInfrastructure_RegistersDbContext()
    {
        var services = new ServiceCollection();

        services.AddScoped<ICurrentOrganizationContext>(_ => new TestOrganizationContext(OrganizationId.New()));
        services.AddFleetyInfrastructure("Host=localhost;Database=fleety;Username=fleety;Password=fleety");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FleetyDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IVehicleRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDriverRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITrackingDeviceRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDriverAssignmentRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDeviceAssignmentRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITrackingDeviceSecretService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAuditRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAuditWriter>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITelemetryRecordRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ILiveTrackingRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITripRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITripHistoryRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IVehicleActivityReportRepository>());
    }

    [Fact]
    public void AddFleetyInfrastructure_RejectsMissingConnectionString()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddFleetyInfrastructure(""));
    }

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }
}
