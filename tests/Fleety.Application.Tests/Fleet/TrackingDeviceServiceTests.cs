using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Application.Tests.Fleet;

public sealed class TrackingDeviceServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesDeviceAndReturnsOneTimeSecret()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryTrackingDeviceRepository();
        var secrets = new FakeSecretService();
        var service = new TrackingDeviceService(
            new TestOrganizationContext(organizationId),
            repository,
            secrets);

        var result = await service.CreateAsync(new(" device-1 ", " HttpJson "));

        Assert.True(result.IsSuccess);
        Assert.Equal("plain-secret-1", result.Value.PlaintextSecret);
        Assert.Equal("device-1", result.Value.Device.ExternalDeviceId);
        Assert.Equal("HttpJson", result.Value.Device.Protocol);
        Assert.Equal("hash:plain-secret-1", repository.Devices.Single().SecretHash);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateActiveExternalDeviceId()
    {
        var organizationId = OrganizationId.New();
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "device-1",
            "HttpJson",
            "hash"));
        var service = new TrackingDeviceService(
            new TestOrganizationContext(organizationId),
            repository,
            new FakeSecretService());

        var result = await service.CreateAsync(new("DEVICE-1", "HttpJson"));

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.Error?.Code);
    }

    [Fact]
    public async Task ListAsync_ExcludesArchivedAndOtherOrganizationDevices()
    {
        var organizationId = OrganizationId.New();
        var inactive = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "inactive",
            "HttpJson",
            "hash");
        inactive.Deactivate();
        var archived = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "archived",
            "HttpJson",
            "hash");
        archived.Archive();
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "active",
            "HttpJson",
            "hash"));
        repository.Devices.Add(inactive);
        repository.Devices.Add(archived);
        repository.Devices.Add(new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "other",
            "HttpJson",
            "hash"));
        var service = new TrackingDeviceService(
            new TestOrganizationContext(organizationId),
            repository,
            new FakeSecretService());

        var devices = await service.ListAsync();

        Assert.Collection(
            devices,
            device => Assert.Equal("active", device.ExternalDeviceId),
            device => Assert.Equal("inactive", device.ExternalDeviceId));
    }

    [Fact]
    public async Task RotateSecretAsync_ReplacesHashAndReturnsNewPlaintextSecret()
    {
        var organizationId = OrganizationId.New();
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "device-1",
            "HttpJson",
            "old-hash");
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(device);
        var service = new TrackingDeviceService(
            new TestOrganizationContext(organizationId),
            repository,
            new FakeSecretService());

        var result = await service.RotateSecretAsync(device.Id.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal("plain-secret-1", result.Value.PlaintextSecret);
        Assert.Equal("hash:plain-secret-1", device.SecretHash);
    }

    [Fact]
    public async Task RotateSecretAsync_WritesAuditRecordWithoutSecretsOrHashes()
    {
        var organizationId = OrganizationId.New();
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            organizationId,
            "device-1",
            "HttpJson",
            "old-hash");
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(device);
        var audit = new CapturingAuditWriter();
        var service = new TrackingDeviceService(
            new TestOrganizationContext(organizationId),
            repository,
            new FakeSecretService(),
            audit);

        var result = await service.RotateSecretAsync(device.Id.Value);

        Assert.True(result.IsSuccess);
        var record = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.TrackingDeviceSecretRotated, record.Action);
        Assert.Equal(AuditTargetTypes.TrackingDevice, record.TargetType);
        Assert.DoesNotContain("plain-secret", record.MetadataText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash:", record.MetadataText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("device-1", record.MetadataText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetAsync_RejectsCrossOrganizationDevice()
    {
        var device = new TrackingDevice(
            TrackingDeviceId.New(),
            OrganizationId.New(),
            "device-1",
            "HttpJson",
            "hash");
        var repository = new InMemoryTrackingDeviceRepository();
        repository.Devices.Add(device);
        var service = new TrackingDeviceService(
            new TestOrganizationContext(OrganizationId.New()),
            repository,
            new FakeSecretService());

        var result = await service.GetAsync(device.Id.Value);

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

    private sealed class FakeSecretService : ITrackingDeviceSecretService
    {
        private int counter;

        public string GenerateSecret()
        {
            counter++;
            return $"plain-secret-{counter}";
        }

        public string HashSecret(string plaintextSecret) => $"hash:{plaintextSecret}";

        public bool VerifySecret(string plaintextSecret, string secretHash) =>
            secretHash == HashSecret(plaintextSecret);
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

    private sealed class InMemoryTrackingDeviceRepository : ITrackingDeviceRepository
    {
        public List<TrackingDevice> Devices { get; } = [];

        public Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
        {
            Devices.Add(device);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActiveExternalDeviceIdAsync(
            OrganizationId organizationId,
            string externalDeviceId,
            TrackingDeviceId? excludedDeviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Devices.Any(device =>
                device.OrganizationId == organizationId
                && device.Status == TrackingDeviceStatuses.Active
                && device.Id != excludedDeviceId
                && string.Equals(device.ExternalDeviceId, externalDeviceId, StringComparison.OrdinalIgnoreCase)));
        }

        public Task<TrackingDevice?> GetByIdAsync(
            OrganizationId organizationId,
            TrackingDeviceId deviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Devices.SingleOrDefault(device =>
                device.OrganizationId == organizationId
                && device.Id == deviceId));
        }

        public Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
            string externalDeviceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                Devices
                    .Where(device => string.Equals(
                        device.ExternalDeviceId,
                        externalDeviceId,
                        StringComparison.OrdinalIgnoreCase))
                    .ToArray());
        }

        public Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                Devices
                    .Where(device => device.OrganizationId == organizationId && !device.IsArchived)
                    .ToArray());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
