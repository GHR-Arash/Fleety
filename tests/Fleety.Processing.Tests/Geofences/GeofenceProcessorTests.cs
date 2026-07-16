using Fleety.Application.Geofences;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.Geofences;

namespace Fleety.Processing.Tests.Geofences;

public sealed class GeofenceProcessorTests
{
    [Fact]
    public async Task ApplyTelemetryAsync_FirstObservationCreatesStateWithoutEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);

        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);

        var state = Assert.Single(repository.States);
        Assert.True(state.IsInside);
        Assert.Empty(repository.Events);
        Assert.Empty(events);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_OutsideToInsideCreatesEnteredEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);
        var insideTelemetry = NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(11), latitude: 35.0, longitude: 51.0);

        var events = await processor.ApplyTelemetryAsync(insideTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(repository.Events);
        Assert.Same(geofenceEvent, Assert.Single(events));
        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.Equal(insideTelemetry.Id, geofenceEvent.SourceTelemetryRecordId);
        Assert.Equal(insideTelemetry.DeviceTimestamp, geofenceEvent.OccurredAt);
        Assert.Equal(insideTelemetry.Latitude, geofenceEvent.Latitude);
        Assert.True(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_InsideToOutsideCreatesExitedEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);
        var outsideTelemetry = NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(11), latitude: 35.02, longitude: 51.0);

        var events = await processor.ApplyTelemetryAsync(outsideTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(repository.Events);
        Assert.Same(geofenceEvent, Assert.Single(events));
        Assert.Equal(GeofenceEventTypes.Exited, geofenceEvent.EventType);
        Assert.Equal(outsideTelemetry.Id, geofenceEvent.SourceTelemetryRecordId);
        Assert.False(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_RepeatedSameStateDoesNotCreateEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(GeofenceId.New())
        ]);
        var processor = NewProcessor(repository);

        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);
        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(11), latitude: 35.0001, longitude: 51.0),
            CancellationToken.None);

        Assert.Empty(repository.Events);
        Assert.Empty(events);
        Assert.True(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_IgnoresOutOfOrderTelemetry()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);

        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(9), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);

        Assert.Empty(repository.Events);
        Assert.Empty(events);
        Assert.True(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DoesNothingWhenNoActiveGeofencesExist()
    {
        var processor = NewProcessor(new InMemoryGeofenceProcessingRepository([]));

        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(OrganizationId.New(), VehicleId.New(), timestamp: Timestamp(10), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);

        Assert.Empty(events);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_PolygonOutsideToInsideCreatesEnteredEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActivePolygonGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.2, longitude: 51.05),
            CancellationToken.None);
        var insideTelemetry = NewTelemetry(
            organizationId,
            vehicleId,
            timestamp: Timestamp(11),
            latitude: 35.05,
            longitude: 51.05);

        var events = await processor.ApplyTelemetryAsync(insideTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(repository.Events);
        Assert.Same(geofenceEvent, Assert.Single(events));
        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.Equal(insideTelemetry.Id, geofenceEvent.SourceTelemetryRecordId);
        Assert.True(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_PolygonInsideToOutsideCreatesExitedEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActivePolygonGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.05, longitude: 51.05),
            CancellationToken.None);
        var outsideTelemetry = NewTelemetry(
            organizationId,
            vehicleId,
            timestamp: Timestamp(11),
            latitude: 35.2,
            longitude: 51.05);

        var events = await processor.ApplyTelemetryAsync(outsideTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(repository.Events);
        Assert.Same(geofenceEvent, Assert.Single(events));
        Assert.Equal(GeofenceEventTypes.Exited, geofenceEvent.EventType);
        Assert.Equal(outsideTelemetry.Id, geofenceEvent.SourceTelemetryRecordId);
        Assert.False(Assert.Single(repository.States).IsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DebounceStartsPendingTransitionWithoutEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository, debounceSeconds: 60);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);

        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10).AddSeconds(15), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);

        var state = Assert.Single(repository.States);
        Assert.False(state.IsInside);
        Assert.True(state.PendingIsInside);
        Assert.Empty(repository.Events);
        Assert.Empty(events);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DebounceClearsPendingTransitionWhenStableStateReturns()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository, debounceSeconds: 60);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10).AddSeconds(15), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);

        var events = await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10).AddSeconds(30), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);

        var state = Assert.Single(repository.States);
        Assert.False(state.IsInside);
        Assert.Null(state.PendingIsInside);
        Assert.Empty(repository.Events);
        Assert.Empty(events);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DebounceCreatesSingleEventWhenCandidatePersists()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository, debounceSeconds: 60);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.02, longitude: 51.0),
            CancellationToken.None);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10).AddSeconds(15), latitude: 35.0, longitude: 51.0),
            CancellationToken.None);
        var confirmingTelemetry = NewTelemetry(
            organizationId,
            vehicleId,
            timestamp: Timestamp(10).AddSeconds(75),
            latitude: 35.0,
            longitude: 51.0);

        var events = await processor.ApplyTelemetryAsync(confirmingTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(repository.Events);
        Assert.Same(geofenceEvent, Assert.Single(events));
        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.Equal(confirmingTelemetry.Id, geofenceEvent.SourceTelemetryRecordId);
        Assert.Equal(confirmingTelemetry.DeviceTimestamp, geofenceEvent.OccurredAt);
        var state = Assert.Single(repository.States);
        Assert.True(state.IsInside);
        Assert.Null(state.PendingIsInside);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DebouncesPolygonTransitions()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var repository = new InMemoryGeofenceProcessingRepository([
            NewActivePolygonGeofence(geofenceId)
        ]);
        var processor = NewProcessor(repository, debounceSeconds: 60);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10), latitude: 35.2, longitude: 51.05),
            CancellationToken.None);
        await processor.ApplyTelemetryAsync(
            NewTelemetry(organizationId, vehicleId, timestamp: Timestamp(10).AddSeconds(15), latitude: 35.05, longitude: 51.05),
            CancellationToken.None);
        var confirmingTelemetry = NewTelemetry(
            organizationId,
            vehicleId,
            timestamp: Timestamp(10).AddSeconds(75),
            latitude: 35.05,
            longitude: 51.05);

        var events = await processor.ApplyTelemetryAsync(confirmingTelemetry, CancellationToken.None);

        var geofenceEvent = Assert.Single(events);
        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.True(Assert.Single(repository.States).IsInside);
    }

    private static ActiveGeofenceForProcessing NewActiveGeofence(GeofenceId geofenceId) =>
        new(
            geofenceId,
            GeofenceShapeTypes.Circle,
            CenterLatitude: 35.0,
            CenterLongitude: 51.0,
            RadiusMeters: 500,
            PolygonVertices: []);

    private static ActiveGeofenceForProcessing NewActivePolygonGeofence(GeofenceId geofenceId) =>
        new(
            geofenceId,
            GeofenceShapeTypes.Polygon,
            CenterLatitude: null,
            CenterLongitude: null,
            RadiusMeters: null,
            PolygonVertices:
            [
                new(0, 35.0, 51.0),
                new(1, 35.0, 51.1),
                new(2, 35.1, 51.1),
                new(3, 35.1, 51.0)
            ]);

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            timestamp,
            timestamp.AddSeconds(2),
            latitude,
            longitude);

    private static GeofenceProcessor NewProcessor(
        IGeofenceProcessingRepository repository,
        int debounceSeconds = 0) =>
        new(
            repository,
            new GeofenceProcessingOptions
            {
                TransitionDebounceSeconds = debounceSeconds
            });

    private sealed class InMemoryGeofenceProcessingRepository(
        IReadOnlyCollection<ActiveGeofenceForProcessing> activeGeofences)
        : IGeofenceProcessingRepository
    {
        public List<GeofenceVehicleState> States { get; } = [];

        public List<GeofenceEvent> Events { get; } = [];

        public Task<IReadOnlyCollection<ActiveGeofenceForProcessing>> ListActiveForVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(activeGeofences);
        }

        public Task<GeofenceVehicleState?> GetStateAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(States.SingleOrDefault(state =>
                state.OrganizationId == organizationId
                && state.VehicleId == vehicleId
                && state.GeofenceId == geofenceId));
        }

        public Task AddStateAsync(GeofenceVehicleState state, CancellationToken cancellationToken)
        {
            States.Add(state);
            return Task.CompletedTask;
        }

        public Task AddEventAsync(GeofenceEvent geofenceEvent, CancellationToken cancellationToken)
        {
            Events.Add(geofenceEvent);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
