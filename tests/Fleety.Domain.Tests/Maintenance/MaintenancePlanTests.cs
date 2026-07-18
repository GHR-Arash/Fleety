using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;

namespace Fleety.Domain.Tests.Maintenance;

public sealed class MaintenancePlanTests
{
    public static TheoryData<int?, decimal?, decimal?> NonPositiveIntervals => new()
    {
        { 0, 10_000, 250 },
        { 180, 0, 250 },
        { 180, 10_000, 0 }
    };

    [Fact]
    public void Constructor_CreatesActivePlanWithTriggers()
    {
        var groupId = VehicleGroupId.New();

        var plan = NewPlan(groupId);

        Assert.Equal("Oil service", plan.Name);
        Assert.Equal("Engine oil and filters", plan.Description);
        Assert.Equal(180, plan.IntervalDays);
        Assert.Equal(10_000, plan.IntervalOdometerMeters);
        Assert.Equal(250, plan.IntervalEngineHours);
        Assert.Equal(MaintenancePlanStatuses.Active, plan.Status);
        Assert.Contains(plan.VehicleGroupAssignments, assignment => assignment.VehicleGroupId == groupId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string name)
    {
        Assert.Throws<ArgumentException>(() => NewPlan(name: name));
    }

    [Fact]
    public void Constructor_RejectsMissingTriggers()
    {
        Assert.Throws<ArgumentException>(() => NewPlan(
            intervalDays: null,
            intervalOdometerMeters: null,
            intervalEngineHours: null));
    }

    [Theory]
    [MemberData(nameof(NonPositiveIntervals))]
    public void Constructor_RejectsNonPositiveIntervals(
        int? intervalDays,
        decimal? intervalOdometerMeters,
        decimal? intervalEngineHours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewPlan(
            intervalDays: intervalDays,
            intervalOdometerMeters: intervalOdometerMeters,
            intervalEngineHours: intervalEngineHours));
    }

    [Fact]
    public void Constructor_RejectsEmptyVehicleGroups()
    {
        Assert.Throws<ArgumentException>(() => NewPlan(vehicleGroupIds: []));
    }

    [Fact]
    public void UpdateDetails_ReplacesDetailsAndDeduplicatesVehicleGroups()
    {
        var plan = NewPlan();
        var groupId = VehicleGroupId.New();

        plan.UpdateDetails(
            " Annual inspection ",
            " Safety inspection ",
            365,
            null,
            null,
            [groupId, groupId]);

        Assert.Equal("Annual inspection", plan.Name);
        Assert.Equal("Safety inspection", plan.Description);
        Assert.Equal(365, plan.IntervalDays);
        Assert.Null(plan.IntervalOdometerMeters);
        Assert.Null(plan.IntervalEngineHours);
        var assignment = Assert.Single(plan.VehicleGroupAssignments);
        Assert.Equal(groupId, assignment.VehicleGroupId);
    }

    [Fact]
    public void ChangeStatus_SupportsInactiveAndActive()
    {
        var plan = NewPlan();

        plan.ChangeStatus(MaintenancePlanStatuses.Inactive);
        Assert.Equal(MaintenancePlanStatuses.Inactive, plan.Status);

        plan.ChangeStatus(MaintenancePlanStatuses.Active);
        Assert.Equal(MaintenancePlanStatuses.Active, plan.Status);
    }

    [Fact]
    public void Archive_MarksPlanArchived()
    {
        var plan = NewPlan();

        plan.Archive();

        Assert.True(plan.IsArchived);
        Assert.NotNull(plan.ArchivedAt);
    }

    [Fact]
    public void AdvanceAfterCompletion_SetsNextDueMarkersFromIntervals()
    {
        var completedAt = DateTimeOffset.UtcNow;
        var plan = NewPlan(intervalDays: 180, intervalOdometerMeters: 10_000, intervalEngineHours: 250);

        plan.AdvanceAfterCompletion(completedAt, 125_000, 450);

        Assert.Equal(completedAt.AddDays(180), plan.NextDueAt);
        Assert.Equal(135_000, plan.NextDueOdometerMeters);
        Assert.Equal(700, plan.NextDueEngineHours);
    }

    private static MaintenancePlan NewPlan(
        VehicleGroupId? vehicleGroupId = null,
        string name = "Oil service",
        int? intervalDays = 180,
        decimal? intervalOdometerMeters = 10_000,
        decimal? intervalEngineHours = 250,
        IReadOnlyCollection<VehicleGroupId>? vehicleGroupIds = null)
    {
        return new MaintenancePlan(
            MaintenancePlanId.New(),
            OrganizationId.New(),
            name,
            "Engine oil and filters",
            intervalDays,
            intervalOdometerMeters,
            intervalEngineHours,
            vehicleGroupIds ?? [vehicleGroupId ?? VehicleGroupId.New()]);
    }
}
