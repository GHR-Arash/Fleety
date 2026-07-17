using Fleety.Application.Alerts;
using Fleety.Application.Telemetry;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.VehicleStates;

namespace Fleety.Processing.Tests.VehicleStates;

public sealed class LatestVehicleStateProcessorTests
{
    [Fact]
    public async Task ApplyTelemetryAsync_CreatesStateForNewVehicle()
    {
        var repository = new InMemoryLatestVehicleStateRepository();
        var processor = NewProcessor(repository);
        var record = NewTelemetryRecord(speedKph: 42, ignitionOn: true);

        var state = await processor.ApplyTelemetryAsync(record, CancellationToken.None);

        Assert.Equal(record.Id, state.LastTelemetryRecordId);
        Assert.Equal(LatestVehicleStateStatuses.Moving, state.Status);
        Assert.Same(state, Assert.Single(repository.States));
        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_DoesNotRegressExistingStateWithOlderTelemetry()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var current = NewTelemetryRecord(organizationId, vehicleId, DateTimeOffset.UtcNow, 35, speedKph: 42, ignitionOn: true);
        var older = NewTelemetryRecord(organizationId, vehicleId, current.DeviceTimestamp.AddSeconds(-30), 36, speedKph: 1, ignitionOn: true);
        var repository = new InMemoryLatestVehicleStateRepository([
            new LatestVehicleState(current, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow)
        ]);
        var processor = NewProcessor(repository);

        var state = await processor.ApplyTelemetryAsync(older, CancellationToken.None);

        Assert.Equal(current.Id, state.LastTelemetryRecordId);
        Assert.Equal(35, state.Latitude);
        Assert.Equal(LatestVehicleStateStatuses.Moving, state.Status);
    }

    [Fact]
    public async Task ApplyTelemetryAsync_ReprocessingSameTelemetryIsNoOp()
    {
        var current = NewTelemetryRecord(speedKph: 42, ignitionOn: true);
        var existing = new LatestVehicleState(current, LatestVehicleStateStatuses.Moving, DateTimeOffset.UtcNow);
        var repository = new InMemoryLatestVehicleStateRepository([existing]);
        var processor = NewProcessor(repository);

        var state = await processor.ApplyTelemetryAsync(current, CancellationToken.None);

        Assert.Same(existing, state);
        Assert.Equal(current.Id, state.LastTelemetryRecordId);
        Assert.Equal(LatestVehicleStateStatuses.Moving, state.Status);
    }

    [Fact]
    public async Task EvaluateOfflineAsync_MarksStaleStatesOffline()
    {
        var now = DateTimeOffset.UtcNow;
        var organizationId = OrganizationId.New();
        var staleRecord = NewTelemetryRecord(organizationId, VehicleId.New(), now.AddMinutes(-10), 35, speedKph: 42, ignitionOn: true);
        var freshRecord = NewTelemetryRecord(organizationId, VehicleId.New(), now.AddMinutes(-1), 36, speedKph: 42, ignitionOn: true);
        var staleState = new LatestVehicleState(staleRecord, LatestVehicleStateStatuses.Moving, now.AddMinutes(-10));
        var freshState = new LatestVehicleState(freshRecord, LatestVehicleStateStatuses.Moving, now.AddMinutes(-1));
        var repository = new InMemoryLatestVehicleStateRepository([staleState, freshState]);
        var processor = NewProcessor(repository);

        var changed = await processor.EvaluateOfflineAsync(organizationId, now, CancellationToken.None);

        Assert.Equal(1, changed);
        Assert.Equal(LatestVehicleStateStatuses.Offline, staleState.Status);
        Assert.Equal(LatestVehicleStateStatuses.Moving, freshState.Status);
    }

    [Fact]
    public async Task EvaluateOfflineAsync_CreatesAlertsForStaleStates()
    {
        var now = DateTimeOffset.UtcNow;
        var organizationId = OrganizationId.New();
        var staleRecord = NewTelemetryRecord(organizationId, VehicleId.New(), now.AddMinutes(-10), 35, speedKph: 42, ignitionOn: true);
        var staleState = new LatestVehicleState(staleRecord, LatestVehicleStateStatuses.Moving, now.AddMinutes(-10));
        var repository = new InMemoryLatestVehicleStateRepository([staleState]);
        var alerts = new CapturingOfflineAlertCreator();
        var processor = NewProcessor(repository, alerts);

        await processor.EvaluateOfflineAsync(organizationId, now, CancellationToken.None);

        var call = Assert.Single(alerts.Calls);
        Assert.Same(staleState, call.LatestVehicleState);
        Assert.Equal(now, call.EvaluatedAt);
    }

    private static LatestVehicleStateProcessor NewProcessor(
        InMemoryLatestVehicleStateRepository repository,
        IOfflineAlertCreator? offlineAlerts = null)
    {
        var options = new VehicleStateProcessingOptions();
        return new LatestVehicleStateProcessor(repository, new VehicleStateCalculator(options), options, offlineAlerts);
    }

    private static TelemetryRecord NewTelemetryRecord(
        double? speedKph = null,
        bool? ignitionOn = null) =>
        NewTelemetryRecord(OrganizationId.New(), VehicleId.New(), DateTimeOffset.UtcNow, 35.6892, speedKph, ignitionOn);

    private static TelemetryRecord NewTelemetryRecord(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset deviceTimestamp,
        double latitude,
        double? speedKph = null,
        bool? ignitionOn = null)
    {
        return new TelemetryRecord(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            deviceTimestamp,
            DateTimeOffset.UtcNow,
            latitude,
            51.3890,
            speedKph: speedKph,
            ignitionOn: ignitionOn);
    }

    private sealed class InMemoryLatestVehicleStateRepository(IEnumerable<LatestVehicleState>? states = null)
        : ILatestVehicleStateRepository
    {
        public List<LatestVehicleState> States { get; } = states?.ToList() ?? [];

        public int SaveChangesCount { get; private set; }

        public Task<LatestVehicleState?> GetByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(States.SingleOrDefault(state => state.OrganizationId == organizationId && state.VehicleId == vehicleId));

        public Task AddAsync(LatestVehicleState latestVehicleState, CancellationToken cancellationToken)
        {
            States.Add(latestVehicleState);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<LatestVehicleState>> ListByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LatestVehicleState>>(
                States.Where(state => state.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingOfflineAlertCreator : IOfflineAlertCreator
    {
        public List<(LatestVehicleState LatestVehicleState, DateTimeOffset EvaluatedAt)> Calls { get; } = [];

        public Task CreateAlertAsync(
            LatestVehicleState latestVehicleState,
            DateTimeOffset evaluatedAt,
            CancellationToken cancellationToken)
        {
            Calls.Add((latestVehicleState, evaluatedAt));
            return Task.CompletedTask;
        }
    }
}
