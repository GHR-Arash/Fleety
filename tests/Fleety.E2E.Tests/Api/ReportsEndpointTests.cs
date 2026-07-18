using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Application.Identity;
using Fleety.Application.Maintenance;
using Fleety.Application.Reports;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class ReportsEndpointTests
{
    [Fact]
    public async Task VehicleActivity_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/reports/vehicle-activity.csv");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task VehicleActivity_ReturnsCsvAttachment()
    {
        var organizationId = OrganizationId.New();
        var row = NewRow(Guid.NewGuid(), "FLT-100");
        await using var app = CreateAuthenticatedApp(new InMemoryVehicleActivityReportRepository([row]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.GetAsync("/api/reports/vehicle-activity.csv");
        var csv = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.EndsWith(".csv", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName, StringComparison.Ordinal);
        Assert.Contains("VehicleId,VehicleGroupId,PlateNumber", csv);
        Assert.Contains("FLT-100", csv);
    }

    [Fact]
    public async Task VehicleActivity_AppliesVehicleGroupFilter()
    {
        var organizationId = OrganizationId.New();
        var groupId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryVehicleActivityReportRepository([
            NewRow(groupId, "MATCH"),
            NewRow(Guid.NewGuid(), "OTHER")
        ]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var csv = await client.GetStringAsync($"/api/reports/vehicle-activity.csv?vehicleGroupId={groupId}");

        Assert.Contains("MATCH", csv);
        Assert.DoesNotContain("OTHER", csv);
    }

    [Fact]
    public async Task VehicleActivity_ReturnsHeaderOnlyCsvWhenNoRowsMatch()
    {
        var organizationId = OrganizationId.New();
        await using var app = CreateAuthenticatedApp(new InMemoryVehicleActivityReportRepository([]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var csv = await client.GetStringAsync("/api/reports/vehicle-activity.csv");

        Assert.Single(csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("VehicleId,VehicleGroupId,PlateNumber", csv);
    }

    [Fact]
    public async Task VehicleActivity_DateOnlyFiltersResolveInOrganizationTimezone()
    {
        var organizationId = OrganizationId.New();
        var groupId = Guid.NewGuid();
        var repository = new InMemoryVehicleActivityReportRepository([NewRow(groupId, "DATE")]);
        var timeZone = NonUtcTimeZone();
        await using var app = CreateAuthenticatedApp(repository, timezone: timeZone.Id);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        _ = await client.GetStringAsync("/api/reports/vehicle-activity.csv?fromDate=2026-07-18&toDate=2026-07-18");

        Assert.NotNull(repository.LastQuery);
        Assert.Equal(OrganizationReportTime.StartOfDay(new DateOnly(2026, 7, 18), timeZone), repository.LastQuery.From);
        Assert.Equal(OrganizationReportTime.EndOfDay(new DateOnly(2026, 7, 18), timeZone), repository.LastQuery.To);
    }

    [Fact]
    public async Task VehicleActivity_ExplicitOffsetsTakePrecedenceOverDateOnlyFilters()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryVehicleActivityReportRepository([NewRow(Guid.NewGuid(), "OFFSET")]);
        await using var app = CreateAuthenticatedApp(repository, timezone: TimeZoneInfo.Utc.Id);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);
        var from = "2026-07-18T03:00:00.0000000%2B03:00";
        var to = "2026-07-18T04:00:00.0000000%2B03:00";

        _ = await client.GetStringAsync(
            $"/api/reports/vehicle-activity.csv?from={from}&to={to}&fromDate=2026-07-19&toDate=2026-07-19");

        Assert.NotNull(repository.LastQuery);
        Assert.Equal(new DateTimeOffset(2026, 7, 18, 3, 0, 0, TimeSpan.FromHours(3)), repository.LastQuery.From);
        Assert.Equal(new DateTimeOffset(2026, 7, 18, 4, 0, 0, TimeSpan.FromHours(3)), repository.LastQuery.To);
    }

    [Fact]
    public async Task VehicleActivity_NarrowsRowsByVehicleGroupClaims()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryVehicleActivityReportRepository([
            NewRow(allowedGroupId, "ALLOW"),
            NewRow(blockedGroupId, "BLOCK")
        ]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value, [allowedGroupId]);

        var csv = await client.GetStringAsync("/api/reports/vehicle-activity.csv");

        Assert.Contains("ALLOW", csv);
        Assert.DoesNotContain("BLOCK", csv);
    }

    [Fact]
    public async Task FocusedVehicleExports_FilterRowsByStatusAndDriver()
    {
        var organizationId = OrganizationId.New();
        var groupId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(new InMemoryVehicleActivityReportRepository([
            NewRow(groupId, "IDLE", LatestVehicleStateStatuses.Idle, hasDriver: true),
            NewRow(groupId, "OFFLINE", LatestVehicleStateStatuses.Offline, hasDriver: false),
            NewRow(groupId, "MOVING", LatestVehicleStateStatuses.Moving, hasDriver: true)
        ]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var idleCsv = await client.GetStringAsync("/api/reports/idle-vehicles.csv");
        var offlineCsv = await client.GetStringAsync("/api/reports/offline-vehicles.csv");
        var driverCsv = await client.GetStringAsync("/api/reports/driver-activity.csv");

        Assert.Contains("IDLE", idleCsv);
        Assert.DoesNotContain("OFFLINE", idleCsv);
        Assert.Contains("OFFLINE", offlineCsv);
        Assert.DoesNotContain("MOVING", offlineCsv);
        Assert.Contains("IDLE", driverCsv);
        Assert.Contains("MOVING", driverCsv);
        Assert.DoesNotContain("OFFLINE", driverCsv);
    }

    [Fact]
    public async Task MaintenanceExport_AppliesAuthorizedServiceFilters()
    {
        var organizationId = OrganizationId.New();
        var matchingGroupId = VehicleGroupId.New();
        var otherGroupId = VehicleGroupId.New();
        var planId = MaintenancePlanId.New();
        var matching = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            planId,
            VehicleId.New(),
            matchingGroupId,
            new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero),
            "Matching");
        var otherGroup = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            planId,
            VehicleId.New(),
            otherGroupId,
            new DateTimeOffset(2026, 7, 18, 9, 0, 0, TimeSpan.Zero),
            "Other group");
        var completed = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            planId,
            VehicleId.New(),
            matchingGroupId,
            new DateTimeOffset(2026, 7, 18, 10, 0, 0, TimeSpan.Zero),
            "Finished note");
        completed.Complete(DateTimeOffset.UtcNow, null, null, null, "Finished note");
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleActivityReportRepository([]),
            new InMemoryMaintenanceRecordRepository([matching, otherGroup, completed]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var csv = await client.GetStringAsync(
            $"/api/reports/maintenance.csv?vehicleGroupId={matchingGroupId.Value}&status={MaintenanceRecordStatuses.Scheduled}");

        Assert.Contains("Matching", csv);
        Assert.DoesNotContain("Other group", csv);
        Assert.DoesNotContain("Finished note", csv);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryVehicleActivityReportRepository repository,
        InMemoryMaintenanceRecordRepository? maintenanceRecords = null,
        string? timezone = null)
    {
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

                    services.RemoveAll<IVehicleActivityReportRepository>();
                    services.RemoveAll<IMaintenanceRecordRepository>();
                    services.RemoveAll<IMaintenancePlanRepository>();
                    services.RemoveAll<IVehicleRepository>();
                    services.RemoveAll<IOrganizationSettingsRepository>();
                    services.AddSingleton<IVehicleActivityReportRepository>(repository);
                    services.AddSingleton<IMaintenanceRecordRepository>(maintenanceRecords ?? new InMemoryMaintenanceRecordRepository([]));
                    services.AddSingleton<IMaintenancePlanRepository>(new InMemoryMaintenancePlanRepository([]));
                    services.AddSingleton<IVehicleRepository>(new InMemoryVehicleRepository([]));
                    services.AddSingleton<IOrganizationSettingsRepository>(
                        new InMemoryOrganizationSettingsRepository(timezone ?? TimeZoneInfo.Utc.Id));
                });
            });
    }

    private static void AddAuthHeaders(HttpClient client, Guid organizationId, IReadOnlyCollection<Guid>? groupIds = null)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

        foreach (var groupId in groupIds ?? [])
        {
            client.DefaultRequestHeaders.Add("X-Test-VehicleGroupId", groupId.ToString());
        }
    }

    private static VehicleActivityReportRow NewRow(
        Guid vehicleGroupId,
        string plateNumber,
        string status = LatestVehicleStateStatuses.Moving,
        bool hasDriver = true)
    {
        return new VehicleActivityReportRow(
            Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            hasDriver ? Guid.NewGuid() : null,
            hasDriver ? "Driver One" : null,
            status,
            new DateTimeOffset(2026, 7, 14, 10, 15, 30, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 14, 10, 15, 32, TimeSpan.Zero),
            2,
            1,
            1,
            1200,
            900,
            5);
    }

    private static TimeZoneInfo NonUtcTimeZone()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time", "India Standard Time" })
        {
            try
            {
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(id);
                if (timeZone.GetUtcOffset(new DateTime(2026, 7, 18)) != TimeSpan.Zero)
                {
                    return timeZone;
                }
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        throw new InvalidOperationException("No non-UTC timezone is available for the test host.");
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

            var identity = new ClaimsIdentity(claims, AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class InMemoryVehicleActivityReportRepository(
        IEnumerable<VehicleActivityReportRow> rows)
        : IVehicleActivityReportRepository
    {
        private readonly List<VehicleActivityReportRow> rows = rows.ToList();

        public Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
            VehicleActivityReportQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            var results = rows
                .Where(row => query.VehicleGroupId is null || row.VehicleGroupId == query.VehicleGroupId)
                .Where(row => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(row.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<VehicleActivityReportRow>>(results);
        }

        public VehicleActivityReportQuery? LastQuery { get; private set; }
    }

    private sealed class InMemoryMaintenanceRecordRepository(IEnumerable<MaintenanceRecord> maintenanceRecords)
        : IMaintenanceRecordRepository
    {
        private readonly List<MaintenanceRecord> maintenanceRecords = maintenanceRecords.ToList();

        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken)
        {
            this.maintenanceRecords.Add(maintenanceRecord);
            return Task.CompletedTask;
        }

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(maintenanceRecords.SingleOrDefault(record =>
                record.OrganizationId == organizationId && record.Id == maintenanceRecordId));

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>(
                maintenanceRecords.Where(record => record.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan> maintenancePlans)
        : IMaintenancePlanRepository
    {
        private readonly List<MaintenancePlan> maintenancePlans = maintenancePlans.ToList();

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(maintenancePlans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(maintenancePlans
                .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle> vehicles) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles.ToList();

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(vehicles
                .Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived)
                .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryOrganizationSettingsRepository(string timezone)
        : IOrganizationSettingsRepository
    {
        public Task<OrganizationSettingsDto?> GetAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, "Test", timezone));

        public Task<OrganizationSettingsDto?> UpdateAsync(
            OrganizationId organizationId,
            string name,
            string defaultTimezone,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, name, defaultTimezone));
    }
}
