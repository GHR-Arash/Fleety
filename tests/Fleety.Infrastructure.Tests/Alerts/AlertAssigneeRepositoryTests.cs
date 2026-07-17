using Fleety.Domain.Identity;
using Fleety.Infrastructure.Alerts;
using Fleety.Infrastructure.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Tests.Alerts;

public sealed class AlertAssigneeRepositoryTests
{
    [Fact]
    public async Task ListActiveAsync_ReturnsOnlyActiveUsersInOrganization()
    {
        await using var database = await TestDatabase.CreateAsync();
        var organizationId = OrganizationId.New();
        var activeUser = NewUser(organizationId.Value, "Dispatcher Jane", isActive: true);
        var inactiveUser = NewUser(organizationId.Value, "Inactive User", isActive: false);
        var otherOrganizationUser = NewUser(Guid.NewGuid(), "Other Dispatcher", isActive: true);
        database.Context.Users.AddRange(activeUser, inactiveUser, otherOrganizationUser);
        await database.Context.SaveChangesAsync();

        var users = await database.Repository.ListActiveAsync(organizationId, CancellationToken.None);
        var activeExists = await database.Repository.ExistsActiveAsync(
            organizationId,
            new UserId(activeUser.Id),
            CancellationToken.None);
        var inactiveExists = await database.Repository.ExistsActiveAsync(
            organizationId,
            new UserId(inactiveUser.Id),
            CancellationToken.None);

        var user = Assert.Single(users);
        Assert.Equal(activeUser.Id, user.UserId);
        Assert.Equal("Dispatcher Jane", user.DisplayName);
        Assert.True(activeExists);
        Assert.False(inactiveExists);
    }

    private static FleetyUser NewUser(Guid organizationId, string displayName, bool isActive) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserName = $"{displayName}@example.test",
            Email = $"{displayName}@example.test",
            DisplayName = displayName,
            IsActive = isActive
        };

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, FleetyDbContext context)
        {
            this.connection = connection;
            Context = context;
            Repository = new AlertAssigneeRepository(context);
        }

        public FleetyDbContext Context { get; }

        public AlertAssigneeRepository Repository { get; }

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
