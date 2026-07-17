using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Alerts;

public sealed class AlertRuleTests
{
    [Fact]
    public void Constructor_CreatesActiveGeofenceEventRule()
    {
        var vehicleGroupId = VehicleGroupId.New();

        var rule = NewRule([vehicleGroupId]);

        Assert.Equal("Depot crossings", rule.Name);
        Assert.Equal(AlertRuleTypes.GeofenceEvent, rule.RuleType);
        Assert.Equal(AlertRuleGeofenceEventModes.EnteredOrExited, rule.GeofenceEventMode);
        Assert.Null(rule.SpeedThresholdKph);
        Assert.Equal(AlertRuleStatuses.Active, rule.Status);
        Assert.Equal(AlertSeverities.Medium, rule.Severity);
        Assert.Equal(300, rule.SuppressionWindowSeconds);
        Assert.Equal(vehicleGroupId, Assert.Single(rule.VehicleGroupAssignments).VehicleGroupId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string name)
    {
        Assert.Throws<ArgumentException>(() => NewRule(name: name));
    }

    [Fact]
    public void Constructor_RejectsUnsupportedRuleType()
    {
        Assert.Throws<ArgumentException>(() => NewRule(ruleType: "Bad"));
    }

    [Fact]
    public void Constructor_CreatesActiveOverspeedRule()
    {
        var rule = NewRule(
            ruleType: AlertRuleTypes.Overspeed,
            speedThresholdKph: 90);

        Assert.Equal(AlertRuleTypes.Overspeed, rule.RuleType);
        Assert.Equal(90, rule.SpeedThresholdKph);
        Assert.Equal(AlertRuleGeofenceEventModes.EnteredOrExited, rule.GeofenceEventMode);
    }

    [Fact]
    public void Constructor_CreatesActiveIdleRule()
    {
        var rule = NewRule(
            ruleType: AlertRuleTypes.Idle,
            idleThresholdSeconds: 900);

        Assert.Equal(AlertRuleTypes.Idle, rule.RuleType);
        Assert.Equal(900, rule.IdleThresholdSeconds);
        Assert.Null(rule.SpeedThresholdKph);
        Assert.Equal(AlertRuleGeofenceEventModes.EnteredOrExited, rule.GeofenceEventMode);
    }

    [Fact]
    public void Constructor_CreatesActiveOfflineRule()
    {
        var rule = NewRule(
            ruleType: AlertRuleTypes.Offline,
            offlineThresholdSeconds: 1800);

        Assert.Equal(AlertRuleTypes.Offline, rule.RuleType);
        Assert.Equal(1800, rule.OfflineThresholdSeconds);
        Assert.Null(rule.SpeedThresholdKph);
        Assert.Null(rule.IdleThresholdSeconds);
        Assert.Equal(AlertRuleGeofenceEventModes.EnteredOrExited, rule.GeofenceEventMode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(AlertRule.MaximumSpeedThresholdKph + 1)]
    public void Constructor_RejectsInvalidOverspeedThreshold(double? speedThresholdKph)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRule(
            ruleType: AlertRuleTypes.Overspeed,
            speedThresholdKph: speedThresholdKph));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(AlertRule.MaximumIdleThresholdSeconds + 1)]
    public void Constructor_RejectsInvalidIdleThreshold(int? idleThresholdSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRule(
            ruleType: AlertRuleTypes.Idle,
            idleThresholdSeconds: idleThresholdSeconds));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(AlertRule.MaximumOfflineThresholdSeconds + 1)]
    public void Constructor_RejectsInvalidOfflineThreshold(int? offlineThresholdSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRule(
            ruleType: AlertRuleTypes.Offline,
            offlineThresholdSeconds: offlineThresholdSeconds));
    }

    [Fact]
    public void Constructor_RejectsUnsupportedMode()
    {
        Assert.Throws<ArgumentException>(() => NewRule(geofenceEventMode: "Bad"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(AlertRule.MaximumSuppressionWindowSeconds + 1)]
    public void Constructor_RejectsInvalidSuppressionWindow(int suppressionWindowSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewRule(suppressionWindowSeconds: suppressionWindowSeconds));
    }

    [Fact]
    public void Constructor_RejectsEmptyVehicleGroups()
    {
        Assert.Throws<ArgumentException>(() => NewRule([]));
    }

    [Fact]
    public void ChangeStatus_ArchivesRule()
    {
        var rule = NewRule();

        rule.ChangeStatus(AlertRuleStatuses.Archived);

        Assert.True(rule.IsArchived);
        Assert.NotNull(rule.ArchivedAt);
    }

    private static AlertRule NewRule(
        IReadOnlyCollection<VehicleGroupId>? vehicleGroupIds = null,
        string name = "Depot crossings",
        string ruleType = AlertRuleTypes.GeofenceEvent,
        string severity = AlertSeverities.Medium,
        string geofenceEventMode = AlertRuleGeofenceEventModes.EnteredOrExited,
        int suppressionWindowSeconds = 300,
        double? speedThresholdKph = null,
        int? idleThresholdSeconds = null,
        int? offlineThresholdSeconds = null) =>
        new(
            AlertRuleId.New(),
            OrganizationId.New(),
            name,
            ruleType,
            severity,
            geofenceEventMode,
            suppressionWindowSeconds,
            vehicleGroupIds ?? [VehicleGroupId.New()],
            speedThresholdKph,
            idleThresholdSeconds,
            offlineThresholdSeconds);
}
