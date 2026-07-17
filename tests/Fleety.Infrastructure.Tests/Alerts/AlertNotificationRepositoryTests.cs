using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;
using Fleety.Domain.Organizations;
using Fleety.Infrastructure.Alerts;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Alerts;

public sealed class AlertNotificationRepositoryTests
{
    [Fact]
    public async Task Repository_ListsUnreadOrganizationNotificationsAndPersistsReadState()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var userId = UserId.New();
        var notification = NewNotification(organizationId, recipientUserId: null);
        var otherOrganizationNotification = NewNotification(OrganizationId.New(), recipientUserId: null);
        database.Context.Organizations.Add(new Organization(organizationId, "Org", "UTC"));
        database.Context.AlertNotifications.AddRange(notification, otherOrganizationNotification);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var unread = await database.Repository.ListAsync(
            organizationId,
            userId,
            unreadOnly: true,
            limit: 10,
            CancellationToken.None);
        var loaded = await database.Repository.GetByIdAsync(
            organizationId,
            notification.Id,
            CancellationToken.None);
        loaded!.MarkRead(DateTimeOffset.UtcNow);
        await database.Repository.SaveChangesAsync(CancellationToken.None);
        database.Context.ChangeTracker.Clear();

        Assert.Equal(notification.Id, Assert.Single(unread).Id);
        var read = await database.Repository.GetByIdAsync(organizationId, notification.Id, CancellationToken.None);
        Assert.Equal(AlertNotificationStatuses.Read, read!.Status);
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

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new AlertNotificationRepository(context);
        }

        public FleetyDbContext Context { get; }

        public AlertNotificationRepository Repository { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<FleetyDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new FleetyDbContext(options);
            await context.Database.EnsureCreatedAsync();

            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
