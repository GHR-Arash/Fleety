using Fleety.Application.Alerts;
using Fleety.Application.Authorization;
using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Alerts;

public sealed class AlertNotificationServiceTests
{
    [Fact]
    public async Task ListAsync_ReturnsCurrentOrganizationNotifications()
    {
        var organizationId = OrganizationId.New();
        var currentUserId = UserId.New();
        var notification = NewNotification(organizationId, recipientUserId: null);
        var repository = new InMemoryAlertNotificationRepository([notification]);
        var service = new AlertNotificationService(
            new TestOrganizationContext(organizationId, currentUserId),
            repository);

        var results = await service.ListAsync();

        var result = Assert.Single(results);
        Assert.Equal(notification.Id.Value, result.Id);
        Assert.Equal(AlertNotificationStatuses.Unread, result.Status);
    }

    [Fact]
    public async Task MarkReadAsync_MarksAuthorizedNotification()
    {
        var organizationId = OrganizationId.New();
        var currentUserId = UserId.New();
        var notification = NewNotification(organizationId, currentUserId);
        var repository = new InMemoryAlertNotificationRepository([notification]);
        var service = new AlertNotificationService(
            new TestOrganizationContext(organizationId, currentUserId),
            repository);

        var result = await service.MarkReadAsync(notification.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertNotificationStatuses.Read, result.Value.Status);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task MarkReadAsync_ReturnsNotFoundForOtherRecipient()
    {
        var organizationId = OrganizationId.New();
        var notification = NewNotification(organizationId, UserId.New());
        var repository = new InMemoryAlertNotificationRepository([notification]);
        var service = new AlertNotificationService(
            new TestOrganizationContext(organizationId, UserId.New()),
            repository);

        var result = await service.MarkReadAsync(notification.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
        Assert.Equal(AlertNotificationStatuses.Unread, notification.Status);
    }

    private static AlertNotification NewNotification(
        OrganizationId organizationId,
        UserId? recipientUserId) =>
        new(
            AlertNotificationId.New(),
            organizationId,
            AlertId.New(),
            recipientUserId,
            "Alert title",
            "Alert body",
            new DateTimeOffset(2026, 7, 17, 11, 0, 0, TimeSpan.Zero));

    private sealed class TestOrganizationContext(OrganizationId organizationId, UserId userId)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = userId;

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.Dispatcher];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryAlertNotificationRepository(
        IEnumerable<AlertNotification>? notifications = null)
        : IAlertNotificationRepository
    {
        private readonly List<AlertNotification> notifications = notifications?.ToList() ?? [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(AlertNotification notification, CancellationToken cancellationToken)
        {
            notifications.Add(notification);
            return Task.CompletedTask;
        }

        public Task<AlertNotification?> GetByIdAsync(
            OrganizationId organizationId,
            AlertNotificationId notificationId,
            CancellationToken cancellationToken) =>
            Task.FromResult(notifications.SingleOrDefault(notification =>
                notification.OrganizationId == organizationId
                && notification.Id == notificationId));

        public Task<IReadOnlyCollection<AlertNotification>> ListAsync(
            OrganizationId organizationId,
            UserId currentUserId,
            bool unreadOnly,
            int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertNotification>>(
                notifications
                    .Where(notification => notification.OrganizationId == organizationId)
                    .Where(notification => notification.RecipientUserId is null
                        || notification.RecipientUserId == currentUserId)
                    .Where(notification => !unreadOnly || notification.Status == AlertNotificationStatuses.Unread)
                    .Take(limit)
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }
}
