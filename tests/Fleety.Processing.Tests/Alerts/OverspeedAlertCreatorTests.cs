using Fleety.Application.Alerts;
using Fleety.Application.LiveTracking;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Processing.Alerts;

namespace Fleety.Processing.Tests.Alerts;

public sealed class OverspeedAlertCreatorTests
{
    [Fact]
    public async Task CreateAlertAsync_CreatesAlertForTelemetryAboveThreshold()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var telemetry = NewTelemetry(organizationId, vehicleId, speedKph: 96);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdKph: 90, AlertSeverities.High);
        var repository = new InMemoryAlertRepository();
        var notifications = new CapturingAlertNotificationWriter();
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId, notifications);

        await creator.CreateAlertAsync(telemetry, CancellationToken.None);

        var alert = Assert.Single(repository.Alerts);
        Assert.Equal(AlertSourceTypes.TelemetryOverspeed, alert.SourceType);
        Assert.Equal(telemetry.Id.Value, alert.SourceEventId);
        Assert.Equal(telemetry.Id, alert.SourceTelemetryRecordId);
        Assert.Equal(rule.Id, alert.AlertRuleId);
        Assert.Equal(vehicleGroupId, alert.VehicleGroupId);
        Assert.Equal(AlertSeverities.High, alert.Severity);
        Assert.Equal("LIVE-1 exceeded 90 kph (96 kph)", alert.Title);
        Assert.Equal(alert.Id, Assert.Single(notifications.Alerts).Id);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(90d)]
    [InlineData(89.9)]
    public async Task CreateAlertAsync_DoesNotCreateAlertWhenSpeedDoesNotExceedThreshold(double? speedKph)
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var telemetry = NewTelemetry(organizationId, vehicleId, speedKph);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdKph: 90);
        var repository = new InMemoryAlertRepository();
        var creator = NewCreator(repository, [rule], organizationId, vehicleGroupId, vehicleId);

        await creator.CreateAlertAsync(telemetry, CancellationToken.None);

        Assert.Empty(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateAlertAsync_SuppressesRecentActiveAlertForSameRule()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var vehicleGroupId = VehicleGroupId.New();
        var telemetry = NewTelemetry(organizationId, vehicleId, speedKph: 96);
        var rule = NewRule(organizationId, vehicleGroupId, thresholdKph: 90);
        var repository = new InMemoryAlertRepository();
        repository.Alerts.Add(new Alert(
            AlertId.New(),
            organizationId,
            vehicleId,
            vehicleGroupId,
            AlertSourceTypes.TelemetryOverspeed,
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

        await creator.CreateAlertAsync(telemetry, CancellationToken.None);

        Assert.Single(repository.Alerts);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    private static OverspeedAlertCreator NewCreator(
        InMemoryAlertRepository repository,
        IReadOnlyCollection<AlertRule> rules,
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        VehicleId vehicleId,
        IAlertNotificationWriter? notifications = null) =>
        new(
            repository,
            new InMemoryAlertRuleRepository(rules),
            new InMemoryLiveTrackingRepository([
                NewVehicleReadModel(organizationId.Value, vehicleGroupId.Value, vehicleId.Value)
            ]),
            notifications);

    private static AlertRule NewRule(
        OrganizationId organizationId,
        VehicleGroupId vehicleGroupId,
        double thresholdKph,
        string severity = AlertSeverities.Medium,
        int suppressionWindowSeconds = 300) =>
        new(
            AlertRuleId.New(),
            organizationId,
            "High speed",
            AlertRuleTypes.Overspeed,
            severity,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            suppressionWindowSeconds,
            [vehicleGroupId],
            thresholdKph);

    private static TelemetryRecord NewTelemetry(
        OrganizationId organizationId,
        VehicleId vehicleId,
        double? speedKph) =>
        new(
            TelemetryRecordId.New(),
            organizationId,
            vehicleId,
            TrackingDeviceId.New(),
            Guid.NewGuid().ToString("N"),
            new DateTimeOffset(2026, 7, 16, 12, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 16, 12, 0, 1, TimeSpan.Zero),
            35.6892,
            51.3890,
            speedKph: speedKph,
            ignitionOn: true);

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
            SpeedKph: 96,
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

        public Task<bool> ExistsBySourceAsync(
            OrganizationId organizationId,
            string sourceType,
            Guid sourceEventId,
            CancellationToken cancellationToken) =>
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

    private sealed class CapturingAlertNotificationWriter : IAlertNotificationWriter
    {
        public List<Alert> Alerts { get; } = [];

        public Task NotifyAlertCreatedAsync(Alert alert, CancellationToken cancellationToken)
        {
            Alerts.Add(alert);
            return Task.CompletedTask;
        }
    }
}
