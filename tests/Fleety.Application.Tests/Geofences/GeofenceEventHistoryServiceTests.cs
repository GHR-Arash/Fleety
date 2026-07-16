using Fleety.Application.Authorization;
using Fleety.Application.Geofences;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Geofences;

public sealed class GeofenceEventHistoryServiceTests
{
    [Fact]
    public async Task ListAsync_FiltersByCurrentVehicleGroupClaims()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryGeofenceEventHistoryRepository([
            NewEventRow(organizationId.Value, allowedGroupId, plateNumber: "ALLOW"),
            NewEventRow(organizationId.Value, blockedGroupId, plateNumber: "BLOCK")
        ]);
        var service = new GeofenceEventHistoryService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);

        var results = await service.ListAsync(new(null, null, null, null, null, null, null));

        var result = Assert.Single(results);
        Assert.Equal("ALLOW", result.Vehicle.PlateNumber);
        Assert.Equal(allowedGroupId, result.Vehicle.VehicleGroupId);
    }

    [Fact]
    public async Task ListAsync_ReturnsEmptyForUnauthorizedRequestedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryGeofenceEventHistoryRepository([
            NewEventRow(organizationId.Value, blockedGroupId, plateNumber: "BLOCK")
        ]);
        var service = new GeofenceEventHistoryService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);

        var results = await service.ListAsync(new(null, blockedGroupId, null, null, null, null, null));

        Assert.Empty(results);
        Assert.Null(repository.LastListQuery);
    }

    [Fact]
    public async Task ListAsync_ReturnsEmptyForUnsupportedEventType()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryGeofenceEventHistoryRepository([
            NewEventRow(organizationId.Value, Guid.NewGuid(), plateNumber: "EVT")
        ]);
        var service = new GeofenceEventHistoryService(
            new TestOrganizationContext(organizationId),
            repository);

        var results = await service.ListAsync(new(null, null, null, "Invalid", null, null, null));

        Assert.Empty(results);
        Assert.Null(repository.LastListQuery);
    }

    [Fact]
    public async Task ListAsync_NormalizesEventTypeAndLimit()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryGeofenceEventHistoryRepository([]);
        var service = new GeofenceEventHistoryService(
            new TestOrganizationContext(organizationId),
            repository);

        await service.ListAsync(new(null, null, null, $" {GeofenceEventTypes.Entered} ", null, null, 9999));

        Assert.Equal(GeofenceEventTypes.Entered, repository.LastListQuery?.EventType);
        Assert.Equal(500, repository.LastListQuery?.Limit);
    }

    [Fact]
    public async Task ListAsync_MapsReadModelToDto()
    {
        var organizationId = OrganizationId.New();
        var row = NewEventRow(organizationId.Value, Guid.NewGuid(), plateNumber: "FLT-100");
        var service = new GeofenceEventHistoryService(
            new TestOrganizationContext(organizationId),
            new InMemoryGeofenceEventHistoryRepository([row]));

        var result = Assert.Single(await service.ListAsync(new(null, null, null, null, null, null, null)));

        Assert.Equal(row.EventId, result.EventId);
        Assert.Equal(row.VehicleId, result.Vehicle.Id);
        Assert.Equal(row.GeofenceId, result.Geofence.Id);
        Assert.Equal(row.GeofenceName, result.Geofence.Name);
        Assert.Equal(row.EventType, result.EventType);
        Assert.Equal(row.SourceTelemetryRecordId, result.SourceTelemetryRecordId);
        Assert.Equal(row.Latitude, result.Latitude);
        Assert.Equal(row.Longitude, result.Longitude);
    }

    internal static GeofenceEventHistoryReadModel NewEventRow(
        Guid organizationId,
        Guid vehicleGroupId,
        string plateNumber,
        string eventType = GeofenceEventTypes.Entered,
        DateTimeOffset? occurredAt = null)
    {
        return new GeofenceEventHistoryReadModel(
            Guid.NewGuid(),
            organizationId,
            Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            Guid.NewGuid(),
            "Depot",
            "Operations",
            eventType,
            occurredAt ?? new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero),
            Guid.NewGuid(),
            35.6892,
            51.3890);
    }

    internal sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.Dispatcher];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds ?? [];
    }

    internal sealed class InMemoryGeofenceEventHistoryRepository(
        IEnumerable<GeofenceEventHistoryReadModel> events)
        : IGeofenceEventHistoryRepository
    {
        private readonly List<GeofenceEventHistoryReadModel> events = events.ToList();

        public GeofenceEventHistoryQuery? LastListQuery { get; private set; }

        public Task<IReadOnlyCollection<GeofenceEventHistoryReadModel>> ListAsync(
            GeofenceEventHistoryQuery query,
            CancellationToken cancellationToken)
        {
            LastListQuery = query;
            var rows = events
                .Where(geofenceEvent => geofenceEvent.OrganizationId == query.OrganizationId)
                .Where(geofenceEvent => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(geofenceEvent.VehicleGroupId))
                .Where(geofenceEvent => query.VehicleGroupId is null || geofenceEvent.VehicleGroupId == query.VehicleGroupId.Value)
                .Where(geofenceEvent => query.EventType is null || geofenceEvent.EventType == query.EventType)
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<GeofenceEventHistoryReadModel>>(rows);
        }
    }
}
