using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Tests.Alerts;

public sealed class AlertNotificationTests
{
    [Fact]
    public void Constructor_CreatesUnreadNotification()
    {
        var notification = NewNotification();

        Assert.Equal(AlertNotificationStatuses.Unread, notification.Status);
        Assert.Null(notification.ReadAt);
        Assert.Equal("Alert title", notification.Title);
        Assert.Equal("Alert body", notification.Body);
    }

    [Fact]
    public void MarkRead_MarksUnreadNotification()
    {
        var notification = NewNotification();
        var readAt = new DateTimeOffset(2026, 7, 17, 12, 0, 0, TimeSpan.Zero);

        notification.MarkRead(readAt);

        Assert.Equal(AlertNotificationStatuses.Read, notification.Status);
        Assert.Equal(readAt, notification.ReadAt);
    }

    private static AlertNotification NewNotification() =>
        new(
            AlertNotificationId.New(),
            OrganizationId.New(),
            AlertId.New(),
            recipientUserId: null,
            " Alert title ",
            " Alert body ",
            new DateTimeOffset(2026, 7, 17, 11, 0, 0, TimeSpan.Zero));
}
