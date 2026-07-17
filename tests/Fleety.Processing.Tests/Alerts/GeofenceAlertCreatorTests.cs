using Fleety.Application.Alerts;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.Alerts;

namespace Fleety.Processing.Tests.Alerts;

public sealed class GeofenceAlertCreatorTests
{
    [Fact]
    public async Task CreateAlertsAsync_CreatesAlertForGeofenceEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Entered);
        var rule = NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.EnteredOrExited, AlertSeverities.High);
        var repository = new InMemoryAlertRepository();
        var creator = new GeofenceAlertCreator(
            repository,
            new InMemoryAlertRuleRepository([rule]),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            new InMemoryGeofenceRepository([
                new Geofence(geofenceId, organizationId, "Depot", "Operations", 35.6892, 51.3890, 500, [vehicleGroupId])
            ]));

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        var alert = Assert.Single(repository.Alerts);
        Assert.Equal(AlertSourceTypes.GeofenceEvent, alert.SourceType);
        Assert.Equal(geofenceEvent.Id.Value, alert.SourceEventId);
        Assert.Equal(rule.Id, alert.AlertRuleId);
        Assert.Equal(vehicleGroupId, alert.VehicleGroupId);
        Assert.Equal(AlertSeverities.High, alert.Severity);
        Assert.Equal("LIVE-1 entered Depot", alert.Title);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertsAsync_SkipsDuplicateSourceEvent()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Exited);
        var repository = new InMemoryAlertRepository();
        repository.Alerts.Add(new Alert(
            AlertId.New(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            AlertSourceTypes.GeofenceEvent,
            geofenceEvent.Id.Value,
            geofenceId,
            geofenceEvent.SourceTelemetryRecordId,
            "Existing",
            AlertSeverities.Medium,
            geofenceEvent.OccurredAt,
            geofenceEvent.Latitude,
            geofenceEvent.Longitude,
            geofenceEvent.OccurredAt));
        var creator = new GeofenceAlertCreator(
            repository,
            new InMemoryAlertRuleRepository([
                NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.EnteredOrExited)
            ]),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            new InMemoryGeofenceRepository([
                new Geofence(geofenceId, organizationId, "Depot", "Operations", 35.6892, 51.3890, 500, [vehicleGroupId])
            ]));

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        Assert.Single(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertsAsync_DoesNotCreateAlertWithoutMatchingRule()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Entered);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(
            repository,
            [],
            organizationId,
            vehicleGroupId,
            vehicleId,
            geofenceId);

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        Assert.Empty(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertsAsync_DoesNotCreateAlertForModeMismatch()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Entered);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(
            repository,
            [NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.Exited)],
            organizationId,
            vehicleGroupId,
            vehicleId,
            geofenceId);

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        Assert.Empty(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertsAsync_SuppressesRecentActiveAlertForSameRule()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var rule = NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.EnteredOrExited);
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Entered);
        var repository = new InMemoryAlertRepository();
        repository.Alerts.Add(new Alert(
            AlertId.New(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            AlertSourceTypes.GeofenceEvent,
            Guid.NewGuid(),
            geofenceId,
            geofenceEvent.SourceTelemetryRecordId,
            "Existing",
            AlertSeverities.Medium,
            geofenceEvent.OccurredAt.AddSeconds(-60),
            geofenceEvent.Latitude,
            geofenceEvent.Longitude,
            geofenceEvent.OccurredAt.AddSeconds(-60),
            rule.Id));
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId, geofenceId);

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        Assert.Single(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertsAsync_CreatesOneAlertPerMatchingRule()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var geofenceId = GeofenceId.New();
        var firstRule = NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.Entered);
        var secondRule = NewRule(organizationId, vehicleGroupId, AlertRuleGeofenceEventModes.EnteredOrExited);
        var geofenceEvent = NewEvent(organizationId, vehicleId, geofenceId, GeofenceEventTypes.Entered);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(repository, [firstRule, secondRule], organizationId, vehicleGroupId, vehicleId, geofenceId);

        await creator.CreateAlertsAsync([geofenceEvent], CancellationToken.None);

        Assert.Equal(2, repository.Alerts.Count);
        Assert.Contains(repository.Alerts, alert => alert.AlertRuleId == firstRule.Id);
        Assert.Contains(repository.Alerts, alert => alert.AlertRuleId == secondRule.Id);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    private static GeofenceAlertCreator NewCreator(
        InMemoryAlertRepository repository,
        IReadOnlyCollection<AlertRule> rules,
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        VehicleId vehicleId,
        GeofenceId geofenceId) =>
        new(
            repository,
            new InMemoryAlertRuleRepository(rules),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            new InMemoryGeofenceRepository([
                new Geofence(geofenceId, organizationId, "Depot", "Operations", 35.6892, 51.3890, 500, [vehicleGroupId])
            ]));

    private static AlertRule NewRule(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        string geofenceEventMode,
        string severity = AlertSeverities.Medium,
        int suppressionWindowSeconds = 300) =>
        new(
            AlertRuleId.New(),
            organizationId,
            "Rule",
            AlertRuleTypes.GeofenceEvent,
            severity,
            geofenceEventMode,
            suppressionWindowSeconds,
            [vehicleGroupId]);

    private static GeofenceEvent NewEvent(
        OrganizationId organizationId,
        VehicleId vehicleId,
        GeofenceId geofenceId,
        string eventType) =>
        new(
            GeofenceEventId.New(),
            organizationId,
            vehicleId,
            geofenceId,
            TelemetryRecordId.New(),
            eventType,
            new DateTimeOffset(2026, 7, 15, 11, 0, 0, TimeSpan.Zero),
            35.6892,
            51.3890);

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
            LatestStatus: LatestVehicleStateStatuses.Moving,
            Latitude: 35.6892,
            Longitude: 51.3890,
            SpeedKph: 42,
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
            GeofenceId? geofenceId,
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
            Task.FromResult<IReadOnlyCollection<AlertRule>>(rules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.GeofenceEvent
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(rules
                .Where(rule =>
                    rule.OrganizationId == organizationId
                    && rule.RuleType == AlertRuleTypes.Overspeed
                    && rule.Status == AlertRuleStatuses.Active
                    && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                .ToArray());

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

    private sealed class InMemoryGeofenceRepository(IEnumerable<Geofence> geofences) : IGeofenceRepository
    {
        private readonly List<Geofence> geofences = geofences.ToList();

        public Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
        {
            geofences.Add(geofence);
            return Task.CompletedTask;
        }

        public Task<Geofence?> GetByIdAsync(OrganizationId organizationId, GeofenceId geofenceId, CancellationToken cancellationToken) =>
            Task.FromResult(geofences.SingleOrDefault(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Id == geofenceId));

        public Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Geofence>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
