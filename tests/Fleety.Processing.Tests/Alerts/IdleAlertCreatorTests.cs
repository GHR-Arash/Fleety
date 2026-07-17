using Fleety.Application.Alerts;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.Alerts;

namespace Fleety.Processing.Tests.Alerts;

public sealed class IdleAlertCreatorTests
{
    [Fact]
    public async Task CreateAlertAsync_CreatesAlertWhenIdleDurationMeetsThreshold()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var firstIdle = NewTelemetry(organizationId, vehicleId, Timestamp(12, 0));
        var telemetry = NewTelemetry(organizationId, vehicleId, Timestamp(12, 15));
        var latestState = NewLatestState(firstIdle, telemetry, LatestVehicleStateStatuses.Idle);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdSeconds: 900, AlertSeverities.High);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId);

        await creator.CreateAlertAsync(telemetry, latestState, CancellationToken.None);

        var alert = Assert.Single(repository.Alerts);
        Assert.Equal(AlertSourceTypes.TelemetryIdle, alert.SourceType);
        Assert.Equal(telemetry.Id.Value, alert.SourceEventId);
        Assert.Equal(telemetry.Id, alert.SourceTelemetryRecordId);
        Assert.Equal(rule.Id, alert.AlertRuleId);
        Assert.Equal(vehicleGroupId, alert.VehicleGroupId);
        Assert.Equal(AlertSeverities.High, alert.Severity);
        Assert.Equal("LIVE-1 idled for at least 15m", alert.Title);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertAsync_DoesNotCreateAlertBeforeThreshold()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var firstIdle = NewTelemetry(organizationId, vehicleId, Timestamp(12, 0));
        var telemetry = NewTelemetry(organizationId, vehicleId, Timestamp(12, 10));
        var latestState = NewLatestState(firstIdle, telemetry, LatestVehicleStateStatuses.Idle);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdSeconds: 900);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId);

        await creator.CreateAlertAsync(telemetry, latestState, CancellationToken.None);

        Assert.Empty(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(LatestVehicleStateStatuses.Moving)]
    [InlineData(LatestVehicleStateStatuses.Stopped)]
    public async Task CreateAlertAsync_DoesNotCreateAlertForNonIdleState(string status)
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var first = NewTelemetry(organizationId, vehicleId, Timestamp(12, 0));
        var telemetry = NewTelemetry(organizationId, vehicleId, Timestamp(12, 15));
        var latestState = NewLatestState(first, telemetry, status);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdSeconds: 900);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId);

        await creator.CreateAlertAsync(telemetry, latestState, CancellationToken.None);

        Assert.Empty(repository.Alerts);
    }

    [Fact]
    public async Task CreateAlertAsync_SuppressesRecentActiveAlertForSameRule()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var firstIdle = NewTelemetry(organizationId, vehicleId, Timestamp(12, 0));
        var telemetry = NewTelemetry(organizationId, vehicleId, Timestamp(12, 15));
        var latestState = NewLatestState(firstIdle, telemetry, LatestVehicleStateStatuses.Idle);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdSeconds: 900);
        var repository = new InMemoryAlertRepository();
        repository.Alerts.Add(new Alert(
            AlertId.New(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            AlertSourceTypes.TelemetryIdle,
            Guid.NewGuid(),
            geofenceId: null,
            TelemetryRecordId.New(),
            "Existing",
            AlertSeverities.Medium,
            telemetry.DeviceTimestamp.AddSeconds(-30),
            telemetry.Latitude,
            telemetry.Longitude,
            telemetry.DeviceTimestamp.AddSeconds(-30),
            rule.Id));
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId);

        await creator.CreateAlertAsync(telemetry, latestState, CancellationToken.None);

        Assert.Single(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    private static IdleAlertCreator NewCreator(
        InMemoryAlertRepository repository,
        IReadOnlyCollection<AlertRule> rules,
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        VehicleId vehicleId) =>
        new(
            repository,
            new InMemoryAlertRuleRepository(rules),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]));

    private static LatestVehicleState NewLatestState(
        TelemetryRecord first,
        TelemetryRecord current,
        string status)
    {
        var state = new LatestVehicleState(first, status, first.ReceivedAt);
        state.ApplyTelemetry(current, status, current.ReceivedAt);
        return state;
    }

    private static AlertRule NewRule(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        int thresholdSeconds,
        string severity = AlertSeverities.Medium,
        int suppressionWindowSeconds = 300) =>
        new(
            AlertRuleId.New(),
            organizationId,
            "Long idle",
            AlertRuleTypes.Idle,
            severity,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            suppressionWindowSeconds,
            [vehicleGroupId],
            idleThresholdSeconds: thresholdSeconds);

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        DateTimeOffset deviceTimestamp) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            deviceTimestamp,
            deviceTimestamp.AddSeconds(1),
            35.6892,
            51.3890,
            speedKph: 0,
            ignitionOn: true);

    private static DateTimeOffset Timestamp(int hour, int minute) =>
        new(2026, 7, 16, hour, minute, 0, TimeSpan.Zero);

    private static LiveVehicleReadModel NewVehicleReadModel(Guid organizationId, Guid vehicleGroupId, Guid vehicleId) =>
        new(
            vehicleId,
            organizationId,
            vehicleGroupId,
            "LIVE-1",
            Vin: null,
            Manufacturer: "Fleety",
            Model: "Verifier",
            ProductionYear: 2026,
            Type: "Van",
            FuelType: "Gasoline",
            Odometer: 100,
            EngineHours: 10,
            Capacity: 2,
            LatestStatus: LatestVehicleStateStatuses.Idle,
            Latitude: 35.6892,
            Longitude: 51.3890,
            SpeedKph: 0,
            HeadingDegrees: 87,
            IgnitionOn: true,
            DeviceTimestamp: DateTimeOffset.UtcNow,
            ReceivedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            IsStale: false,
            DriverId: null,
            DriverDisplayName: null,
            DeviceId: null,
            DeviceExternalDeviceId: null,
            DeviceProtocol: null);

    private sealed class InMemoryAlertRepository : IAlertRepository
    {
        public List<Alert> Alerts { get; } = [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(Alert alert, CancellationToken cancellationToken)
        {
            Alerts.Add(alert);
            return Task.CompletedTask;
        }

        public Task<Alert?> GetByIdAsync(OrganizationId organizationId, AlertId alertId, CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.SingleOrDefault(alert => alert.OrganizationId == organizationId && alert.Id == alertId));

        public Task<bool> ExistsBySourceAsync(OrganizationId organizationId, string sourceType, Guid sourceEventId, CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.Any(alert =>
                alert.OrganizationId == organizationId
                && alert.SourceType == sourceType
                && alert.SourceEventId == sourceEventId));

        public Task<bool> ExistsActiveWithinSuppressionWindowAsync(
            OrganizationId organizationId,
            AlertRuleId alertRuleId,
            VehicleId vehicleId,
            Domain.Geofences.GeofenceId? geofenceId,
            string sourceType,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.Any(alert =>
                alert.OrganizationId == organizationId
                && alert.AlertRuleId == alertRuleId
                && alert.VehicleId == vehicleId
                && alert.GeofenceId == geofenceId
                && alert.SourceType == sourceType
                && alert.Status is AlertStatuses.Open or AlertStatuses.Acknowledged
                && alert.OccurredAt >= from
                && alert.OccurredAt <= to));

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryAlertRuleRepository(IEnumerable<AlertRule> rules) : IAlertRuleRepository
    {
        private readonly List<AlertRule> rules = rules.ToList();

        public Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<AlertRule?> GetByIdAsync(OrganizationId organizationId, AlertRuleId alertRuleId, CancellationToken cancellationToken) =>
            Task.FromResult(rules.SingleOrDefault(rule => rule.OrganizationId == organizationId && rule.Id == alertRuleId));

        public Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(rules
                .Where(rule => rule.OrganizationId == organizationId && !rule.IsArchived)
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>([]);

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>([]);

        public Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(rules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Idle
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryLiveTrackingRepository(IEnumerable<LiveVehicleReadModel> vehicles)
        : ILiveTrackingRepository
    {
        private readonly List<LiveVehicleReadModel> vehicles = vehicles.ToList();

        public Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(LiveVehicleQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LiveVehicleReadModel>>([]);

        public Task<LiveVehicleReadModel?> GetVehicleAsync(Guid organizationId, Guid vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.VehicleId == vehicleId));

        public Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(LiveVehicleTrailQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>([]);
    }
}
