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
        Assert.Throws<ArgumentException>(() => NewRule(ruleType: "Overspeed"));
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
        int suppressionWindowSeconds = 300) =>
        new(
            AlertRuleId.New(),
            OrganizationId.New(),
            name,
            ruleType,
            severity,
            geofenceEventMode,
            suppressionWindowSeconds,
            vehicleGroupIds ?? [VehicleGroupId.New()]);
}
