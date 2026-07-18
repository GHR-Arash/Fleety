using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Persistence;

public sealed class FleetyDbContextTests
{
    [Fact]
    public void Context_UsesFleetyDefaultSchema()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        Assert.Equal(FleetyDbContext.DefaultSchema, context.Model.GetDefaultSchema());
    }

    [Fact]
    public void Context_MapsOrganizations()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        Assert.NotNull(context.Model.FindEntityType("Fleety.Domain.Organizations.Organization"));
    }

    [Fact]
    public void Context_MapsVehicleGroups()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.VehicleGroup");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "Name"]));
    }

    [Fact]
    public void Context_MapsVehicles()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.Vehicle");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("VehicleGroupId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "PlateNumber", "Status"]));
    }

    [Fact]
    public void Context_MapsDrivers()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.Driver");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "Status"]));
    }

    [Fact]
    public void Context_MapsTrackingDevices()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.TrackingDevice");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "ExternalDeviceId", "Status"]));
    }

    [Fact]
    public void Context_MapsDriverAssignments()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.DriverAssignment");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("VehicleId"));
        Assert.NotNull(entityType.FindProperty("DriverId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "VehicleId", "EndedAt"]));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "DriverId", "EndedAt"]));
    }

    [Fact]
    public void Context_MapsDeviceAssignments()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Fleet.DeviceAssignment");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("VehicleId"));
        Assert.NotNull(entityType.FindProperty("TrackingDeviceId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "VehicleId", "EndedAt"]));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "TrackingDeviceId", "EndedAt"]));
    }

    [Fact]
    public void Context_MapsAuditRecords()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Auditing.AuditRecord");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.Equal("jsonb", entityType.FindProperty("MetadataJson")?.GetColumnType());
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "OccurredAt"]));
    }

    [Fact]
    public void Context_MapsTelemetryRecords()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Telemetry.TelemetryRecord");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("VehicleId"));
        Assert.NotNull(entityType.FindProperty("TrackingDeviceId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "TrackingDeviceId", "IdempotencyKey"]));
    }

    [Fact]
    public void Context_MapsTrips()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Trips.Trip");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("VehicleId"));
        Assert.NotNull(entityType.FindProperty("DriverId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "VehicleId", "EndedAt"]));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "StartedAt"]));
    }

    [Fact]
    public void Context_MapsTripRoutePoints()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Trips.TripRoutePoint");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("TripId"));
        Assert.NotNull(entityType.FindProperty("SourceTelemetryRecordId"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name)
                .SequenceEqual(["TripId", "SourceTelemetryRecordId"]));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name)
                .SequenceEqual(["TripId", "Sequence"]));
    }

    [Fact]
    public void Context_MapsMaintenancePlans()
    {
        var options = new DbContextOptionsBuilder<FleetyDbContext>()
            .UseNpgsql("Host=localhost;Database=fleety;Username=fleety;Password=fleety")
            .Options;

        using var context = new FleetyDbContext(options);

        var entityType = context.Model.FindEntityType("Fleety.Domain.Maintenance.MaintenancePlan");
        var assignmentType = context.Model.FindEntityType("Fleety.Domain.Maintenance.MaintenancePlanVehicleGroupAssignment");

        Assert.NotNull(entityType);
        Assert.NotNull(entityType.FindProperty("OrganizationId"));
        Assert.NotNull(entityType.FindProperty("IntervalOdometerMeters"));
        Assert.NotNull(entityType.FindNavigation("VehicleGroupAssignments"));
        Assert.Contains(entityType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["OrganizationId", "Status"]));
        Assert.NotNull(assignmentType);
        Assert.Contains(assignmentType.GetKeys(), key =>
            key.Properties.Select(property => property.Name)
                .SequenceEqual(["MaintenancePlanId", "VehicleGroupId"]));
    }
}
