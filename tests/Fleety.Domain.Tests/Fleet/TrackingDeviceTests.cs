using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Fleet;

public sealed class TrackingDeviceTests
{
    [Fact]
    public void Constructor_CreatesActiveDevice()
    {
        var organizationId = OrganizationId.New();

        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            " device-1 ",
            " HttpJson ",
            " hash ");

        Assert.Equal(organizationId, device.OrganizationId);
        Assert.Equal("device-1", device.ExternalDeviceId);
        Assert.Equal("HttpJson", device.Protocol);
        Assert.Equal("hash", device.SecretHash);
        Assert.Equal(TrackingDeviceStatuses.Active, device.Status);
    }

    [Fact]
    public void Constructor_RejectsBlankExternalDeviceId()
    {
        Assert.Throws<ArgumentException>(() =>
            new TrackingDevice(
                TrackingDeviceId.New(),
                OrganizationId.New(),
                " ",
                "HttpJson",
                "hash"));
    }

    [Fact]
    public void DeactivateAndActivate_ChangeStatus()
    {
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "device-1",
            "HttpJson",
            "hash");

        device.Deactivate();
        Assert.Equal(TrackingDeviceStatuses.Inactive, device.Status);

        device.Activate();
        Assert.Equal(TrackingDeviceStatuses.Active, device.Status);
    }

    [Fact]
    public void ReplaceSecretHash_StoresOnlyHashValue()
    {
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "device-1",
            "HttpJson",
            "hash");

        device.ReplaceSecretHash("new-hash");

        Assert.Equal("new-hash", device.SecretHash);
    }

    [Fact]
    public void Archive_PreventsLaterChanges()
    {
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "device-1",
            "HttpJson",
            "hash");

        device.Archive();

        Assert.True(device.IsArchived);
        Assert.Equal(TrackingDeviceStatuses.Archived, device.Status);
        Assert.Throws<InvalidOperationException>(() => device.Activate());
        Assert.Throws<InvalidOperationException>(() => device.ReplaceSecretHash("new-hash"));
    }
}
