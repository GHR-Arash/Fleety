using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Alerts;
using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class AlertsEndpointTests
{
    [Fact]
    public async Task List_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/alerts");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task List_ReturnsAuthorizedFilteredAlerts()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = VehicleGroupId.New();
        var blockedGroupId = VehicleGroupId.New();
        var allowed = NewAlert(organizationId, allowedGroupId, "ALLOW");
        var blocked = NewAlert(organizationId, blockedGroupId, "BLOCK");
        await using var app = CreateAuthenticatedApp([allowed, blocked]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId.Value]);

        var results = await client.GetFromJsonAsync<AlertDto[]>("/api/alerts?status=Open");

        var result = Assert.Single(results!);
        Assert.Equal(allowed.Id.Value, result.AlertId);
        Assert.Equal("ALLOW", result.Vehicle.PlateNumber);
    }

    [Fact]
    public async Task AcknowledgeAndResolve_UpdateAuthorizedAlert()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New(), "ACTION");
        await using var app = CreateAuthenticatedApp([alert]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var acknowledged = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/acknowledge", new { });
        var acknowledgedAlert = await acknowledged.Content.ReadFromJsonAsync<AlertDto>();
        var resolved = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/resolve", new { });
        var resolvedAlert = await resolved.Content.ReadFromJsonAsync<AlertDto>();

        Assert.Equal(HttpStatusCode.OK, acknowledged.StatusCode);
        Assert.Equal(AlertStatuses.Acknowledged, acknowledgedAlert!.Status);
        Assert.Equal(HttpStatusCode.OK, resolved.StatusCode);
        Assert.Equal(AlertStatuses.Resolved, resolvedAlert!.Status);
    }

    [Fact]
    public async Task AssignUnassignAndAddNote_UpdateAuthorizedAlert()
    {
        var organizationId = OrganizationId.New();
        var userId = Guid.NewGuid();
        var selectedUserId = Guid.NewGuid();
        var alert = NewAlert(organizationId, VehicleGroupId.New(), "ACTION");
        await using var app = CreateAuthenticatedApp(
            [alert],
            [new AlertAssigneeDto(selectedUserId, "Dispatcher", "dispatcher@example.test")]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, userId: userId);

        var assigned = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/assign-to-me", new { });
        var assignedAlert = await assigned.Content.ReadFromJsonAsync<AlertDto>();
        var assignedToUser = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/assign", new { UserId = selectedUserId });
        var assignedToUserAlert = await assignedToUser.Content.ReadFromJsonAsync<AlertDto>();
        var noted = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/notes", new { Body = "Driver contacted" });
        var notedAlert = await noted.Content.ReadFromJsonAsync<AlertDto>();
        var unassigned = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/unassign", new { });
        var unassignedAlert = await unassigned.Content.ReadFromJsonAsync<AlertDto>();

        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(userId, assignedAlert!.AssignedToUserId);
        Assert.Equal(HttpStatusCode.OK, assignedToUser.StatusCode);
        Assert.Equal(selectedUserId, assignedToUserAlert!.AssignedToUserId);
        Assert.Equal(HttpStatusCode.OK, noted.StatusCode);
        Assert.Equal("Driver contacted", Assert.Single(notedAlert!.Notes).Body);
        Assert.Equal(HttpStatusCode.OK, unassigned.StatusCode);
        Assert.Null(unassignedAlert!.AssignedToUserId);
    }

    [Fact]
    public async Task Escalate_UpdatesAuthorizedAlert()
    {
        var organizationId = OrganizationId.New();
        var userId = Guid.NewGuid();
        var alert = NewAlert(organizationId, VehicleGroupId.New(), "ESCALATE");
        await using var app = CreateAuthenticatedApp([alert]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, userId: userId);

        var response = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/escalate", new { });
        var escalated = await response.Content.ReadFromJsonAsync<AlertDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, escalated!.EscalationLevel);
        Assert.Equal(userId, escalated.EscalatedByUserId);
    }

    [Fact]
    public async Task Notifications_ListAndMarkRead()
    {
        var organizationId = OrganizationId.New();
        var notification = new AlertNotification(
            AlertNotificationId.New(),
            organizationId,
            AlertId.New(),
            recipientUserId: null,
            "Alert notification",
            "High alert from TelemetryOverspeed",
            DateTimeOffset.UtcNow);
        await using var app = CreateAuthenticatedApp([], notifications: [notification]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var listed = await client.GetFromJsonAsync<AlertNotificationDto[]>("/api/alert-notifications?unreadOnly=true");
        var marked = await client.PostAsJsonAsync($"/api/alert-notifications/{notification.Id.Value}/read", new { });
        var markedNotification = await marked.Content.ReadFromJsonAsync<AlertNotificationDto>();

        Assert.Equal(notification.Id.Value, Assert.Single(listed!).Id);
        Assert.Equal(HttpStatusCode.OK, marked.StatusCode);
        Assert.Equal(AlertNotificationStatuses.Read, markedNotification!.Status);
    }

    [Fact]
    public async Task Resolve_ReturnsNotFoundForUnauthorizedVehicleGroup()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New(), "BLOCKED");
        await using var app = CreateAuthenticatedApp([alert]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [Guid.NewGuid()]);

        using var response = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/resolve", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Acknowledge_ReturnsConflictForResolvedAlert()
    {
        var organizationId = OrganizationId.New();
        var alert = NewAlert(organizationId, VehicleGroupId.New(), "RESOLVED");
        alert.Resolve(UserId.New(), Timestamp(12));
        await using var app = CreateAuthenticatedApp([alert]);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync($"/api/alerts/{alert.Id.Value}/acknowledge", new { });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        IEnumerable<Alert> alerts,
        IEnumerable<AlertAssigneeDto>? assignees = null,
        IEnumerable<AlertNotification>? notifications = null)
    {
        var repository = new InMemoryAlertRepository(alerts);
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                        options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.AuthenticationScheme,
                        _ => { });

                    services.RemoveAll<IAlertRepository>();
                    services.RemoveAll<IAlertReadRepository>();
                    services.RemoveAll<IAlertAssigneeRepository>();
                    services.RemoveAll<IAlertNotificationRepository>();
                    services.RemoveAll<IAuditWriter>();
                    services.AddSingleton<IAlertRepository>(repository);
                    services.AddSingleton<IAlertReadRepository>(new InMemoryAlertReadRepository(repository.Alerts));
                    services.AddSingleton<IAlertAssigneeRepository>(new InMemoryAlertAssigneeRepository(assignees));
                    services.AddSingleton<IAlertNotificationRepository>(new InMemoryAlertNotificationRepository(notifications));
                    services.AddSingleton<IAuditWriter>(NullAuditWriter.Instance);
                });
            });
    }

    private static void AddAuthHeaders(
        HttpClient client,
        Guid organizationId,
        IReadOnlyCollection<Guid>? groupIds = null,
        Guid? userId = null)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", (userId ?? Guid.NewGuid()).ToString());

        foreach (var groupId in groupIds ?? [])
        {
            client.DefaultRequestHeaders.Add("X-Test-VehicleGroupId", groupId.ToString());
        }
    }

    private static Alert NewAlert(OrganizationId organizationId, VehicleGroupId vehicleGroupId, string plateNumber)
    {
        var alert = new Alert(
            AlertId.New(),
            organizationId,
            VehicleId.New(),
            vehicleGroupId,
            AlertSourceTypes.GeofenceEvent,
            Guid.NewGuid(),
            GeofenceId.New(),
            TelemetryRecordId.New(),
            $"{plateNumber} entered Depot",
            AlertSeverities.Medium,
            Timestamp(11),
            35.6892,
            51.3890,
            Timestamp(11));
        PlateNumbers[alert.Id.Value] = plateNumber;
        return alert;
    }

    private static readonly Dictionary<Guid, string> PlateNumbers = [];

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private sealed class InMemoryAlertRepository(IEnumerable<Alert> alerts) : IAlertRepository
    {
        public List<Alert> Alerts { get; } = alerts.ToList();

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
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryAlertReadRepository(List<Alert> alerts) : IAlertReadRepository
    {
        public Task<IReadOnlyCollection<AlertReadModel>> ListAsync(AlertListQuery query, CancellationToken cancellationToken)
        {
            var rows = alerts
                .Where(alert => alert.OrganizationId.Value == query.OrganizationId)
                .Where(alert => query.Status is null || alert.Status == query.Status)
                .Where(alert => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(alert.VehicleGroupId.Value))
                .Select(ToReadModel)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<AlertReadModel>>(rows);
        }

        public Task<AlertReadModel?> GetAsync(Guid organizationId, Guid alertId, CancellationToken cancellationToken) =>
            Task.FromResult(alerts
                .Where(alert => alert.OrganizationId.Value == organizationId && alert.Id.Value == alertId)
                .Select(ToReadModel)
                .SingleOrDefault());

        private static AlertReadModel ToReadModel(Alert alert) =>
            new(
                alert.Id.Value,
                alert.OrganizationId.Value,
                alert.VehicleId.Value,
                alert.VehicleGroupId.Value,
                PlateNumbers.GetValueOrDefault(alert.Id.Value, "FLT-100"),
                alert.GeofenceId?.Value,
                "Depot",
                "Operations",
                alert.SourceType,
                alert.SourceEventId,
                alert.AlertRuleId?.Value,
                alert.SourceTelemetryRecordId?.Value,
                alert.Title,
                alert.Severity,
                alert.Status,
                alert.OccurredAt,
                alert.Latitude,
                alert.Longitude,
                alert.CreatedAt,
                alert.UpdatedAt,
                alert.AcknowledgedAt,
                alert.AcknowledgedByUserId?.Value,
                alert.ResolvedAt,
                alert.ResolvedByUserId?.Value,
                alert.AssignedToUserId?.Value,
                alert.AssignedAt,
                alert.EscalationLevel,
                alert.EscalatedAt,
                alert.EscalatedByUserId?.Value,
                alert.Notes
                    .Select(note => new AlertNoteReadModel(
                        note.Id.Value,
                        note.AuthorUserId.Value,
                        note.Body,
                        note.CreatedAt))
                    .ToArray());
    }

    private sealed class InMemoryAlertAssigneeRepository(
        IEnumerable<AlertAssigneeDto>? assignees = null)
        : IAlertAssigneeRepository
    {
        private readonly List<AlertAssigneeDto> assignees = assignees?.ToList() ?? [];

        public Task<IReadOnlyCollection<AlertAssigneeDto>> ListActiveAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertAssigneeDto>>(assignees.ToArray());

        public Task<bool> ExistsActiveAsync(
            OrganizationId organizationId,
            UserId userId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignees.Any(assignee => assignee.UserId == userId.Value));
    }

    private sealed class InMemoryAlertNotificationRepository(
        IEnumerable<AlertNotification>? notifications = null)
        : IAlertNotificationRepository
    {
        private readonly List<AlertNotification> notifications = notifications?.ToList() ?? [];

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

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string AuthenticationScheme = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-OrganizationId", out var organizationId)
                || !Request.Headers.TryGetValue("X-Test-UserId", out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Role, FleetyRoles.Dispatcher)
            };

            foreach (var groupId in Request.Headers["X-Test-VehicleGroupId"])
            {
                claims.Add(new Claim(FleetyClaimTypes.VehicleGroupId, groupId!));
            }

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationScheme));
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
