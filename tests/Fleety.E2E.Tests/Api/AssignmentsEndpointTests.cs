using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Api;

public sealed class AssignmentsEndpointTests
{
    [Fact]
    public async Task DriverAssign_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.PostAsJsonAsync(
            "/api/driver-assignments",
            new CreateDriverAssignmentRequest(Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task DriverAssignEndAndList_WorksForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var driverAssignments = new InMemoryDriverAssignmentRepository();
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryTrackingDeviceRepository(),
            driverAssignments,
            new InMemoryDeviceAssignmentRepository());
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var assignResponse = await client.PostAsJsonAsync(
            "/api/driver-assignments",
            new CreateDriverAssignmentRequest(vehicle.Id.Value, driver.Id.Value));
        var assigned = await assignResponse.Content.ReadFromJsonAsync<DriverAssignmentDto>();
        using var endResponse = await client.PatchAsync(
            $"/api/driver-assignments/{assigned!.Id}/end",
            content: null);
        var history = await client.GetFromJsonAsync<DriverAssignmentDto[]>(
            $"/api/drivers/{driver.Id.Value}/assignments");

        Assert.Equal(HttpStatusCode.Created, assignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, endResponse.StatusCode);
        var assignment = Assert.Single(history!);
        Assert.Equal(vehicle.Id.Value, assignment.VehicleId);
        Assert.NotNull(assignment.EndedAt);
        Assert.False(driverAssignments.Assignments.Single().IsActive);
    }

    [Fact]
    public async Task DriverAssign_ReturnsConflictWhenVehicleAlreadyAssigned()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var otherDriver = new Driver(DriverId.New(), organizationId, "John Driver");
        var driverAssignments = new InMemoryDriverAssignmentRepository([
            new DriverAssignment(DriverAssignmentId.New(), organizationId, vehicle.Id, otherDriver.Id, DateTimeOffset.UtcNow)
        ]);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver, otherDriver]),
            new InMemoryTrackingDeviceRepository(),
            driverAssignments,
            new InMemoryDeviceAssignmentRepository());
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            "/api/driver-assignments",
            new CreateDriverAssignmentRequest(vehicle.Id.Value, driver.Id.Value));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeviceAssignEndAndList_WorksForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        var deviceAssignments = new InMemoryDeviceAssignmentRepository();
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDriverAssignmentRepository(),
            deviceAssignments);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var assignResponse = await client.PostAsJsonAsync(
            $"/api/vehicles/{vehicle.Id.Value}/device-assignment",
            new CreateDeviceAssignmentRequest(device.Id.Value));
        using var endResponse = await client.DeleteAsync(
            $"/api/vehicles/{vehicle.Id.Value}/device-assignment");
        var history = await client.GetFromJsonAsync<DeviceAssignmentDto[]>(
            $"/api/vehicles/{vehicle.Id.Value}/device-assignments");

        Assert.Equal(HttpStatusCode.Created, assignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, endResponse.StatusCode);
        var assignment = Assert.Single(history!);
        Assert.Equal(device.Id.Value, assignment.TrackingDeviceId);
        Assert.NotNull(assignment.EndedAt);
        Assert.False(deviceAssignments.Assignments.Single().IsActive);
    }

    [Fact]
    public async Task DriverAssignAndEnd_WriteAuditRecords()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var audit = new CapturingAuditWriter();
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            audit);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var assignResponse = await client.PostAsJsonAsync(
            "/api/driver-assignments",
            new CreateDriverAssignmentRequest(vehicle.Id.Value, driver.Id.Value));
        var assigned = await assignResponse.Content.ReadFromJsonAsync<DriverAssignmentDto>();
        using var endResponse = await client.PatchAsync(
            $"/api/driver-assignments/{assigned!.Id}/end",
            content: null);

        Assert.Equal(HttpStatusCode.Created, assignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, endResponse.StatusCode);
        Assert.Contains(audit.Records, record => record.Action == AuditActions.DriverAssignmentCreated);
        Assert.Contains(audit.Records, record => record.Action == AuditActions.DriverAssignmentEnded);
    }

    [Fact]
    public async Task DeviceAssign_ReturnsConflictWhenDeviceAlreadyAssigned()
    {
        var organizationId = OrganizationId.New();
        var vehicle = NewVehicle(organizationId);
        var otherVehicle = NewVehicle(organizationId);
        var device = NewDevice(organizationId);
        var deviceAssignments = new InMemoryDeviceAssignmentRepository([
            new DeviceAssignment(DeviceAssignmentId.New(), organizationId, otherVehicle.Id, device.Id, DateTimeOffset.UtcNow)
        ]);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleRepository([vehicle, otherVehicle]),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDriverAssignmentRepository(),
            deviceAssignments);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        using var response = await client.PostAsJsonAsync(
            $"/api/vehicles/{vehicle.Id.Value}/device-assignment",
            new CreateDeviceAssignmentRequest(device.Id.Value));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryVehicleRepository vehicles,
        InMemoryDriverRepository drivers,
        InMemoryTrackingDeviceRepository devices,
        InMemoryDriverAssignmentRepository driverAssignments,
        InMemoryDeviceAssignmentRepository deviceAssignments,
        IAuditWriter? auditWriter = null)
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

                    services.RemoveAll<IVehicleRepository>();
                    services.RemoveAll<IDriverRepository>();
                    services.RemoveAll<ITrackingDeviceRepository>();
                    services.RemoveAll<IDriverAssignmentRepository>();
                    services.RemoveAll<IDeviceAssignmentRepository>();
                    services.RemoveAll<IAuditWriter>();
                    services.AddSingleton<IVehicleRepository>(vehicles);
                    services.AddSingleton<IDriverRepository>(drivers);
                    services.AddSingleton<ITrackingDeviceRepository>(devices);
                    services.AddSingleton<IDriverAssignmentRepository>(driverAssignments);
                    services.AddSingleton<IDeviceAssignmentRepository>(deviceAssignments);
                    services.AddSingleton<IAuditWriter>(auditWriter ?? NullAuditWriter.Instance);
                });
            });
    }

    private static void AddAuthHeaders(HttpClient client, Guid organizationId)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());
    }

    private static Vehicle NewVehicle(OrganizationId organizationId) =>
        new(VehicleId.New(), organizationId, VehicleGroupId.New(), Guid.NewGuid().ToString("N"));

    private static TrackingDevice NewDevice(OrganizationId organizationId) =>
        new(TrackingDeviceId.New(), organizationId, Guid.NewGuid().ToString("N"), "HttpJson", "hash");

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

            var identity = new ClaimsIdentity(
            [
                new Claim(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, FleetyRoles.OrganizationAdministrator)
            ], AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class CapturingAuditWriter : IAuditWriter
    {
        public List<CapturedAuditRecord> Records { get; } = [];

        public Task RecordAsync(
            string action,
            string targetType,
            Guid targetId,
            IReadOnlyDictionary<string, object?> metadata,
            CancellationToken cancellationToken)
        {
            Records.Add(new CapturedAuditRecord(action, targetType, targetId));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed record CapturedAuditRecord(string Action, string TargetType, Guid TargetId);

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle>? vehicles = null) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles?.ToList() ?? [];

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            vehicles.Add(vehicle);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActivePlateAsync(OrganizationId organizationId, string plateNumber, VehicleId? excludedVehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Vehicle?> GetByIdAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle => vehicle.OrganizationId == organizationId && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(vehicles.Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverRepository(IEnumerable<Driver>? drivers = null) : IDriverRepository
    {
        private readonly List<Driver> drivers = drivers?.ToList() ?? [];

        public Task AddAsync(Driver driver, CancellationToken cancellationToken)
        {
            drivers.Add(driver);
            return Task.CompletedTask;
        }

        public Task<Driver?> GetByIdAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult(drivers.SingleOrDefault(driver => driver.OrganizationId == organizationId && driver.Id == driverId));

        public Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Driver>>(drivers.Where(driver => driver.OrganizationId == organizationId && !driver.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryTrackingDeviceRepository(IEnumerable<TrackingDevice>? devices = null)
        : ITrackingDeviceRepository
    {
        private readonly List<TrackingDevice> devices = devices?.ToList() ?? [];

        public Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
        {
            devices.Add(device);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActiveExternalDeviceIdAsync(OrganizationId organizationId, string externalDeviceId, TrackingDeviceId? excludedDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<TrackingDevice?> GetByIdAsync(OrganizationId organizationId, TrackingDeviceId deviceId, CancellationToken cancellationToken) =>
            Task.FromResult(devices.SingleOrDefault(device => device.OrganizationId == organizationId && device.Id == deviceId));

        public Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(string externalDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                devices.Where(device => string.Equals(device.ExternalDeviceId, externalDeviceId, StringComparison.OrdinalIgnoreCase)).ToArray());

        public Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(devices.Where(device => device.OrganizationId == organizationId && !device.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverAssignmentRepository(IEnumerable<DriverAssignment>? assignments = null)
        : IDriverAssignmentRepository
    {
        public List<DriverAssignment> Assignments { get; } = assignments?.ToList() ?? [];

        public Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DriverAssignment?> GetByIdAsync(OrganizationId organizationId, DriverAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.Id == assignmentId));

        public Task<DriverAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId && assignment.IsActive));

        public Task<DriverAssignment?> GetActiveByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.DriverId == driverId && assignment.IsActive));

        public Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DriverAssignment>>(Assignments.Where(assignment => assignment.OrganizationId == organizationId && assignment.DriverId == driverId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDeviceAssignmentRepository(IEnumerable<DeviceAssignment>? assignments = null)
        : IDeviceAssignmentRepository
    {
        public List<DeviceAssignment> Assignments { get; } = assignments?.ToList() ?? [];

        public Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DeviceAssignment?> GetByIdAsync(OrganizationId organizationId, DeviceAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.Id == assignmentId));

        public Task<DeviceAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId && assignment.IsActive));

        public Task<DeviceAssignment?> GetActiveByDeviceAsync(OrganizationId organizationId, TrackingDeviceId trackingDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.TrackingDeviceId == trackingDeviceId && assignment.IsActive));

        public Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DeviceAssignment>>(Assignments.Where(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
