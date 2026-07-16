using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Geofences;

public sealed class GeofenceServiceTests
{
    [Fact]
    public async Task CreatePolygonAsync_CreatesPolygonGeofence()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var geofences = new InMemoryGeofenceRepository();
        var service = new GeofenceService(
            new TestOrganizationContext(organizationId),
            geofences,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.CreatePolygonAsync(new(
            "Depot Polygon",
            "Depot",
            SquareVertices(),
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal(GeofenceShapeTypes.Polygon, result.Value.ShapeType);
        Assert.Null(result.Value.CenterLatitude);
        Assert.Equal(4, result.Value.PolygonVertices.Count);
        Assert.Single(geofences.Geofences);
    }

    [Fact]
    public async Task CreatePolygonAsync_RejectsVehicleGroupFromAnotherOrganization()
    {
        var organizationId = OrganizationId.New();
        var otherGroup = new VehicleGroup(VehicleGroupId.New(), OrganizationId.New(), "Other");
        var service = new GeofenceService(
            new TestOrganizationContext(organizationId),
            new InMemoryGeofenceRepository(),
            new InMemoryVehicleGroupRepository([otherGroup]));

        var result = await service.CreatePolygonAsync(new(
            "Depot Polygon",
            "Depot",
            SquareVertices(),
            [otherGroup.Id.Value]));

        Assert.False(result.IsSuccess);
        Assert.Equal("validation_error", result.Error?.Code);
    }

    [Fact]
    public async Task UpdatePolygonAsync_ReplacesExistingCircleShape()
    {
        var organizationId = OrganizationId.New();
        var group = new VehicleGroup(VehicleGroupId.New(), organizationId, "North");
        var geofence = new Geofence(
            GeofenceId.New(),
            organizationId,
            "Depot",
            "Depot",
            35.0,
            51.0,
            250,
            [group.Id]);
        var geofences = new InMemoryGeofenceRepository([geofence]);
        var service = new GeofenceService(
            new TestOrganizationContext(organizationId),
            geofences,
            new InMemoryVehicleGroupRepository([group]));

        var result = await service.UpdatePolygonAsync(new(
            geofence.Id.Value,
            "Depot Polygon",
            "Depot",
            SquareVertices(),
            [group.Id.Value]));

        Assert.True(result.IsSuccess);
        Assert.Equal(GeofenceShapeTypes.Polygon, result.Value.ShapeType);
        Assert.Null(result.Value.RadiusMeters);
        Assert.Equal(4, result.Value.PolygonVertices.Count);
    }

    private static GeofencePolygonVertexDto[] SquareVertices() =>
    [
        new(0, 35.0, 51.0),
        new(1, 35.0, 51.1),
        new(2, 35.1, 51.1),
        new(3, 35.1, 51.0)
    ];

    private sealed class TestOrganizationContext(
        OrganizationId organizationId)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.OrganizationAdministrator];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryGeofenceRepository(IEnumerable<Geofence>? geofences = null)
        : IGeofenceRepository
    {
        public List<Geofence> Geofences { get; } = geofences?.ToList() ?? [];

        public Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
        {
            Geofences.Add(geofence);
            return Task.CompletedTask;
        }

        public Task<Geofence?> GetByIdAsync(
            OrganizationId organizationId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Geofences.SingleOrDefault(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Id == geofenceId));

        public Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Geofence>>(
                Geofences.Where(geofence => geofence.OrganizationId == organizationId && !geofence.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup> groups)
        : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> groups = groups.ToList();

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                groups.Where(group => group.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
