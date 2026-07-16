using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class DriverServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesDriverForCurrentOrganization()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryDriverRepository();
        var service = new DriverService(new TestOrganizationContext(organizationId), repository);

        var result = await service.CreateAsync(new(
            " Jane Driver ",
            "jane@example.com",
            "555-0100",
            "LIC-1",
            new DateOnly(2028, 1, 1)));

        Assert.True(result.IsSuccess);
        Assert.Equal(organizationId.Value, result.Value.OrganizationId);
        Assert.Equal("Jane Driver", result.Value.DisplayName);
        Assert.Single(repository.Drivers);
    }

    [Fact]
    public async Task ListActiveAsync_ExcludesArchivedButIncludesSuspendedDrivers()
    {
        var organizationId = OrganizationId.New();
        var active = new Driver(DriverId.New(), organizationId, "Active");
        var suspended = new Driver(DriverId.New(), organizationId, "Suspended");
        suspended.Suspend();
        var archived = new Driver(DriverId.New(), organizationId, "Archived");
        archived.Archive();
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(active);
        repository.Drivers.Add(suspended);
        repository.Drivers.Add(archived);
        repository.Drivers.Add(new Driver(DriverId.New(), OrganizationId.New(), "Other"));
        var service = new DriverService(new TestOrganizationContext(organizationId), repository);

        var drivers = await service.ListActiveAsync();

        Assert.Collection(
            drivers,
            driver => Assert.Equal("Active", driver.DisplayName),
            driver => Assert.Equal("Suspended", driver.DisplayName));
    }

    [Fact]
    public async Task UpdateStatusAsync_SuspendsAndActivatesDriver()
    {
        var organizationId = OrganizationId.New();
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(driver);
        var service = new DriverService(new TestOrganizationContext(organizationId), repository);

        var suspended = await service.UpdateStatusAsync(new(driver.Id.Value, DriverStatuses.Suspended));
        var active = await service.UpdateStatusAsync(new(driver.Id.Value, DriverStatuses.Active));

        Assert.True(suspended.IsSuccess);
        Assert.Equal(DriverStatuses.Suspended, suspended.Value.Status);
        Assert.True(active.IsSuccess);
        Assert.Equal(DriverStatuses.Active, active.Value.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_WritesAuditRecord()
    {
        var organizationId = OrganizationId.New();
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(driver);
        var audit = new CapturingAuditWriter();
        var service = new DriverService(new TestOrganizationContext(organizationId), repository, audit);

        var result = await service.UpdateStatusAsync(new(driver.Id.Value, DriverStatuses.Suspended));

        Assert.True(result.IsSuccess);
        var record = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.DriverStatusChanged, record.Action);
        Assert.Equal(AuditTargetTypes.Driver, record.TargetType);
        Assert.Contains("Suspended", record.MetadataText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetAsync_RejectsCrossOrganizationDriver()
    {
        var organizationId = OrganizationId.New();
        var driver = new Driver(DriverId.New(), OrganizationId.New(), "Other");
        var repository = new InMemoryDriverRepository();
        repository.Drivers.Add(driver);
        var service = new DriverService(new TestOrganizationContext(organizationId), repository);

        var result = await service.GetAsync(driver.Id.Value);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error?.Code);
    }

    private sealed class TestOrganizationContext(OrganizationId organizationId) : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = [];
    }

    private sealed class InMemoryDriverRepository : IDriverRepository
    {
        public List<Driver> Drivers { get; } = [];

        public Task AddAsync(Driver driver, CancellationToken cancellationToken)
        {
            Drivers.Add(driver);
            return Task.CompletedTask;
        }

        public Task<Driver?> GetByIdAsync(
            OrganizationId organizationId,
            DriverId driverId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Drivers.SingleOrDefault(driver =>
                driver.OrganizationId == organizationId
                && driver.Id == driverId));
        }

        public Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Driver>>(
                Drivers
                    .Where(driver => driver.OrganizationId == organizationId && !driver.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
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
            Records.Add(new CapturedAuditRecord(
                action,
                targetType,
                targetId,
                string.Join("|", metadata.Select(pair => $"{pair.Key}={pair.Value}"))));

            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed record CapturedAuditRecord(
        string Action,
        string TargetType,
        Guid TargetId,
        string MetadataText);
}
