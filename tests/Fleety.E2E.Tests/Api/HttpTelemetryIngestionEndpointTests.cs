using System.Net;
using System.Net.Http.Json;
using Fleety.Application.Fleet;
using Fleety.Application.Alerts;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Application.Operations;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Ingestion.Contracts;
using Fleety.Ingestion.Http;
using Fleety.Processing.Geofences;
using Fleety.Processing.VehicleStates;
using Fleety.Web.Operations;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fleety.E2E.Tests.Api;

public sealed class HttpTelemetryIngestionEndpointTests
{
    [Fact]
    public async Task Post_ReturnsAcceptedForValidAssignedActiveDevice()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var telemetry = new InMemoryTelemetryRecordRepository();
        var latestStates = new InMemoryLatestVehicleStateRepository();
        var publisher = new CapturingLiveTrackingUpdatePublisher();
        var geofenceEventPublisher = new CapturingGeofenceEventPublisher();
        var geofenceAlertCreator = new CapturingGeofenceAlertCreator();
        var overspeedAlertCreator = new CapturingOverspeedAlertCreator();
        var idleAlertCreator = new CapturingIdleAlertCreator();
        var tripProcessor = new CapturingTripProcessor();
        var geofenceProcessor = new CapturingGeofenceProcessor();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            telemetry,
            latestStates,
            publisher,
            tripProcessor: tripProcessor,
            geofenceProcessor: geofenceProcessor,
            geofenceEventPublisher: geofenceEventPublisher,
            geofenceAlertCreator: geofenceAlertCreator,
            overspeedAlertCreator: overspeedAlertCreator,
            idleAlertCreator: idleAlertCreator);
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var record = Assert.Single(telemetry.Records);
        Assert.Equal(organizationId, record.OrganizationId);
        Assert.Equal(vehicleId, record.VehicleId);
        Assert.Equal(device.Id, record.TrackingDeviceId);
        Assert.Equal("message-1", record.IdempotencyKey);
        var latestState = Assert.Single(latestStates.States);
        Assert.Equal(record.Id, latestState.LastTelemetryRecordId);
        Assert.Equal(LatestVehicleStateStatuses.Moving, latestState.Status);
        Assert.Equal(record.Latitude, latestState.Latitude);
        var publishedState = Assert.Single(publisher.PublishedStates);
        Assert.Equal(latestState.VehicleId, publishedState.VehicleId);
        var tripProcessingCall = Assert.Single(tripProcessor.Calls);
        Assert.Equal(record.Id, tripProcessingCall.TelemetryRecord.Id);
        var geofenceProcessingCall = Assert.Single(geofenceProcessor.Calls);
        Assert.Equal(record.Id, geofenceProcessingCall.Id);
        Assert.Empty(geofenceEventPublisher.PublishedEvents);
        Assert.Empty(geofenceAlertCreator.CreatedEvents);
        Assert.Same(record, Assert.Single(overspeedAlertCreator.CreatedTelemetry));
        var idleCall = Assert.Single(idleAlertCreator.Calls);
        Assert.Same(record, idleCall.TelemetryRecord);
        Assert.Same(latestState, idleCall.LatestVehicleState);
    }

    [Fact]
    public async Task Post_PublishesGeofenceEventsReturnedByProcessor()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var telemetry = new InMemoryTelemetryRecordRepository();
        var geofenceEventPublisher = new CapturingGeofenceEventPublisher();
        var geofenceAlertCreator = new CapturingGeofenceAlertCreator();
        var geofenceProcessor = new CapturingGeofenceProcessor
        {
            EventsToReturn =
            [
                new GeofenceEvent(
                    GeofenceEventId.New(),
                    organizationId,
                    vehicleId,
                    GeofenceId.New(),
                    TelemetryRecordId.New(),
                    GeofenceEventTypes.Entered,
                    DateTimeOffset.UtcNow,
                    35.6892,
                    51.3890)
            ]
        };
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            telemetry,
            geofenceProcessor: geofenceProcessor,
            geofenceEventPublisher: geofenceEventPublisher,
            geofenceAlertCreator: geofenceAlertCreator);
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Same(
            Assert.Single(geofenceProcessor.EventsToReturn),
            Assert.Single(geofenceEventPublisher.PublishedEvents));
        Assert.Same(
            Assert.Single(geofenceProcessor.EventsToReturn),
            Assert.Single(geofenceAlertCreator.CreatedEvents));
    }

    [Fact]
    public async Task Post_DebouncesGeofenceEventsBeforePublishingAndAlertCreation()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var geofenceId = GeofenceId.New();
        var device = NewDevice(organizationId);
        var telemetry = new InMemoryTelemetryRecordRepository();
        var geofenceRepository = new InMemoryGeofenceProcessingRepository([
            NewActiveGeofence(geofenceId)
        ]);
        var geofenceProcessor = new GeofenceProcessor(
            geofenceRepository,
            new GeofenceProcessingOptions { TransitionDebounceSeconds = 60 });
        var geofenceEventPublisher = new CapturingGeofenceEventPublisher();
        var geofenceAlertCreator = new CapturingGeofenceAlertCreator();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            telemetry,
            geofenceProcessor: geofenceProcessor,
            geofenceEventPublisher: geofenceEventPublisher,
            geofenceAlertCreator: geofenceAlertCreator);
        using var client = app.CreateClient();

        AddDeviceHeaders(client, "secret", "message-outside");
        using var outsideResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId) with
            {
                timestamp = Timestamp(10),
                latitude = 35.02,
                longitude = 51.0
            });
        AddDeviceHeaders(client, "secret", "message-pending");
        using var pendingResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId) with
            {
                timestamp = Timestamp(10).AddSeconds(15),
                latitude = 35.0,
                longitude = 51.0
            });
        AddDeviceHeaders(client, "secret", "message-confirmed");
        using var confirmedResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId) with
            {
                timestamp = Timestamp(10).AddSeconds(75),
                latitude = 35.0,
                longitude = 51.0
            });

        Assert.Equal(HttpStatusCode.Accepted, outsideResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, pendingResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, confirmedResponse.StatusCode);
        var geofenceEvent = Assert.Single(geofenceRepository.Events);
        Assert.Equal(GeofenceEventTypes.Entered, geofenceEvent.EventType);
        Assert.Equal(Timestamp(10).AddSeconds(75), geofenceEvent.OccurredAt);
        Assert.Same(geofenceEvent, Assert.Single(geofenceEventPublisher.PublishedEvents));
        Assert.Same(geofenceEvent, Assert.Single(geofenceAlertCreator.CreatedEvents));
        var state = Assert.Single(geofenceRepository.States);
        Assert.True(state.IsInside);
        Assert.Null(state.PendingIsInside);
    }

    [Fact]
    public async Task Post_ReturnsUnauthorizedForMissingCredentials()
    {
        var device = NewDevice(OrganizationId.New());
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(TelemetryIngestionDefaults.IdempotencyKeyHeaderName, "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized,
            $"Expected 401, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Post_ReturnsUnauthorizedForInvalidSecret()
    {
        var device = NewDevice(OrganizationId.New());
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "wrong", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized,
            $"Expected 401, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Post_ReturnsForbiddenForInactiveDevice()
    {
        var device = NewDevice(OrganizationId.New());
        device.Deactivate();
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_ReturnsConflictForDuplicateIdempotencyKey()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var telemetry = new InMemoryTelemetryRecordRepository([
            new TelemetryRecord(
                TelemetryRecordId.New(),
                organizationId,
                vehicleId,
                device.Id,
                "message-1",
                DateTimeOffset.UtcNow.AddSeconds(-30),
                DateTimeOffset.UtcNow,
                35,
                51)
        ]);
        var publisher = new CapturingLiveTrackingUpdatePublisher();
        var geofenceEventPublisher = new CapturingGeofenceEventPublisher();
        var geofenceAlertCreator = new CapturingGeofenceAlertCreator();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            telemetry,
            publisher: publisher,
            geofenceEventPublisher: geofenceEventPublisher,
            geofenceAlertCreator: geofenceAlertCreator);
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(telemetry.Records);
        Assert.Empty(publisher.PublishedStates);
        Assert.Empty(geofenceEventPublisher.PublishedEvents);
        Assert.Empty(geofenceAlertCreator.CreatedEvents);
    }

    [Fact]
    public async Task Post_DoesNotProcessTripForDuplicateIdempotencyKey()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var telemetry = new InMemoryTelemetryRecordRepository([
            new TelemetryRecord(
                TelemetryRecordId.New(),
                organizationId,
                vehicleId,
                device.Id,
                "message-1",
                DateTimeOffset.UtcNow.AddSeconds(-30),
                DateTimeOffset.UtcNow,
                35,
                51)
        ]);
        var tripProcessor = new CapturingTripProcessor();
        var geofenceProcessor = new CapturingGeofenceProcessor();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            telemetry,
            tripProcessor: tripProcessor,
            geofenceProcessor: geofenceProcessor);
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(tripProcessor.Calls);
        Assert.Empty(geofenceProcessor.Calls);
    }

    [Fact]
    public async Task Post_ReturnsUnprocessableForMissingActiveAssignment()
    {
        var device = NewDevice(OrganizationId.New());
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    [Fact]
    public async Task Post_ReturnsBadRequestForMissingIdempotencyKey()
    {
        var device = NewDevice(OrganizationId.New());
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("DeviceKey", "secret");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_RecordsTelemetryIngestionOutcomes()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var metrics = new CapturingOperationalTelemetryMetrics();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            new InMemoryTelemetryRecordRepository(),
            metrics: metrics);
        using var client = app.CreateClient();

        AddDeviceHeaders(client, "secret", "message-1");
        using var acceptedResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));
        client.DefaultRequestHeaders.Authorization = null;
        client.DefaultRequestHeaders.Remove(TelemetryIngestionDefaults.IdempotencyKeyHeaderName);
        using var unauthorizedResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Accepted, acceptedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);
        Assert.Collection(
            metrics.IngestionSamples,
            sample => Assert.Equal(TelemetryIngestionStatus.Accepted.ToString(), sample.Status),
            sample => Assert.Equal(TelemetryIngestionStatus.Unauthorized.ToString(), sample.Status));
    }

    [Fact]
    public async Task Post_RecordsTelemetryProcessingFailureAndProblemOutcome()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var metrics = new CapturingOperationalTelemetryMetrics();
        var tripProcessor = new CapturingTripProcessor
        {
            ExceptionToThrow = new InvalidOperationException("trip processing failed")
        };
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            new InMemoryTelemetryRecordRepository(),
            tripProcessor: tripProcessor,
            metrics: metrics);
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Collection(
            metrics.IngestionSamples,
            sample => Assert.Equal("Problem", sample.Status));
        var failure = Assert.Single(metrics.ProcessingFailureSamples);
        Assert.Equal("TripProcessing", failure.Stage);
        Assert.Equal(nameof(InvalidOperationException), failure.ExceptionType);
        Assert.Equal("trip processing failed", failure.Message);
    }

    [Fact]
    public async Task Post_ReturnsTooManyRequestsWhenDevicePartitionExceedsRateLimit()
    {
        var organizationId = OrganizationId.New();
        var vehicleId = VehicleId.New();
        var device = NewDevice(organizationId);
        var metrics = new CapturingOperationalTelemetryMetrics();
        await using var app = CreateApp(
            [device],
            [new DeviceAssignment(DeviceAssignmentId.New(), organizationId, vehicleId, device.Id, DateTimeOffset.UtcNow)],
            new InMemoryTelemetryRecordRepository(),
            metrics: metrics,
            rateLimitOptions: new TelemetryIngestionRateLimitOptions
            {
                Enabled = true,
                PermitLimit = 1,
                WindowSeconds = 60
            });
        using var client = app.CreateClient();

        AddDeviceHeaders(client, "secret", "message-1");
        using var acceptedResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));
        AddDeviceHeaders(client, "secret", "message-2");
        using var limitedResponse = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId));

        Assert.Equal(HttpStatusCode.Accepted, acceptedResponse.StatusCode);
        Assert.Equal((HttpStatusCode)429, limitedResponse.StatusCode);
        Assert.True(limitedResponse.Headers.RetryAfter?.Delta?.TotalSeconds >= 1);
        Assert.Collection(
            metrics.IngestionSamples,
            sample => Assert.Equal(TelemetryIngestionStatus.Accepted.ToString(), sample.Status),
            sample => Assert.Equal("RateLimited", sample.Status));
    }

    [Fact]
    public async Task Post_ReturnsUnprocessableForImpossibleCoordinates()
    {
        var device = NewDevice(OrganizationId.New());
        await using var app = CreateApp([device], [], new InMemoryTelemetryRecordRepository());
        using var client = app.CreateClient();
        AddDeviceHeaders(client, "secret", "message-1");

        using var response = await client.PostAsJsonAsync(
            TelemetryIngestionDefaults.HttpTelemetryRoute,
            ValidPayload(device.ExternalDeviceId) with { latitude = 91 });

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateApp(
        IEnumerable<TrackingDevice> devices,
        IEnumerable<DeviceAssignment> assignments,
        InMemoryTelemetryRecordRepository telemetryRecords,
        InMemoryLatestVehicleStateRepository? latestVehicleStates = null,
        CapturingLiveTrackingUpdatePublisher? publisher = null,
        CapturingTripProcessor? tripProcessor = null,
        IGeofenceProcessor? geofenceProcessor = null,
        CapturingGeofenceEventPublisher? geofenceEventPublisher = null,
        CapturingGeofenceAlertCreator? geofenceAlertCreator = null,
        CapturingOverspeedAlertCreator? overspeedAlertCreator = null,
        CapturingIdleAlertCreator? idleAlertCreator = null,
        CapturingOperationalTelemetryMetrics? metrics = null,
        TelemetryIngestionRateLimitOptions? rateLimitOptions = null)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<ITrackingDeviceRepository>();
                    services.RemoveAll<ITrackingDeviceSecretService>();
                    services.RemoveAll<IDeviceAssignmentRepository>();
                    services.RemoveAll<IDriverAssignmentRepository>();
                    services.RemoveAll<ITelemetryRecordRepository>();
                    services.RemoveAll<ILatestVehicleStateRepository>();
                    services.RemoveAll<ITripProcessor>();
                    services.RemoveAll<IGeofenceProcessor>();
                    services.RemoveAll<ILiveTrackingUpdatePublisher>();
                    services.RemoveAll<IGeofenceEventPublisher>();
                    services.RemoveAll<IGeofenceAlertCreator>();
                    services.RemoveAll<IOverspeedAlertCreator>();
                    services.RemoveAll<IIdleAlertCreator>();
                    services.RemoveAll<IOperationalTelemetryMetrics>();
                    services.RemoveAll<TelemetryIngestionRateLimitOptions>();
                    services.RemoveAll<InMemoryTelemetryIngestionRateLimiter>();
                    var resolvedRateLimitOptions = rateLimitOptions ?? new TelemetryIngestionRateLimitOptions();
                    resolvedRateLimitOptions.Normalize();
                    services.AddSingleton<ITrackingDeviceRepository>(
                        new InMemoryTrackingDeviceRepository(devices));
                    services.AddSingleton<ITrackingDeviceSecretService>(new FakeSecretService());
                    services.AddSingleton<IDeviceAssignmentRepository>(
                        new InMemoryDeviceAssignmentRepository(assignments));
                    services.AddSingleton<IDriverAssignmentRepository>(
                        new InMemoryDriverAssignmentRepository());
                    services.AddSingleton<ITelemetryRecordRepository>(telemetryRecords);
                    services.AddSingleton<ILatestVehicleStateRepository>(
                        latestVehicleStates ?? new InMemoryLatestVehicleStateRepository());
                    services.AddSingleton(new VehicleStateProcessingOptions());
                    services.AddScoped<VehicleStateCalculator>();
                    services.AddScoped<ILatestVehicleStateProcessor, LatestVehicleStateProcessor>();
                    services.AddSingleton<ITripProcessor>(
                        tripProcessor ?? new CapturingTripProcessor());
                    services.AddSingleton<IGeofenceProcessor>(
                        geofenceProcessor ?? new CapturingGeofenceProcessor());
                    services.AddSingleton<ILiveTrackingUpdatePublisher>(
                        publisher ?? new CapturingLiveTrackingUpdatePublisher());
                    services.AddSingleton<IGeofenceEventPublisher>(
                        geofenceEventPublisher ?? new CapturingGeofenceEventPublisher());
                    services.AddSingleton<IGeofenceAlertCreator>(
                        geofenceAlertCreator ?? new CapturingGeofenceAlertCreator());
                    services.AddSingleton<IOverspeedAlertCreator>(
                        overspeedAlertCreator ?? new CapturingOverspeedAlertCreator());
                    services.AddSingleton<IIdleAlertCreator>(
                        idleAlertCreator ?? new CapturingIdleAlertCreator());
                    services.AddSingleton<IOperationalTelemetryMetrics>(
                        metrics ?? new CapturingOperationalTelemetryMetrics());
                    services.AddSingleton(resolvedRateLimitOptions);
                    services.AddSingleton<InMemoryTelemetryIngestionRateLimiter>();
                });
            });
    }

    private static void AddDeviceHeaders(HttpClient client, string secret, string idempotencyKey)
    {
        client.DefaultRequestHeaders.Authorization = new("DeviceKey", secret);
        client.DefaultRequestHeaders.Remove(TelemetryIngestionDefaults.IdempotencyKeyHeaderName);
        client.DefaultRequestHeaders.Add(TelemetryIngestionDefaults.IdempotencyKeyHeaderName, idempotencyKey);
    }

    private static TrackingDevice NewDevice(OrganizationId organizationId) =>
        new(TrackingDeviceId.New(), organizationId, "tracker-001", "HttpJson", "hash:secret");

    private static TelemetryPayload ValidPayload(string deviceId) =>
        new(
            deviceId,
            DateTimeOffset.UtcNow.AddSeconds(-30),
            35.6892,
            51.3890,
            42.5,
            87,
            1180,
            8,
            true,
            12543000,
            361200,
            82);

    private static DateTimeOffset Timestamp(int hour) =>
        new(2026, 7, 15, hour, 0, 0, TimeSpan.Zero);

    private static ActiveGeofenceForProcessing NewActiveGeofence(GeofenceId geofenceId) =>
        new(
            geofenceId,
            GeofenceShapeTypes.Circle,
            CenterLatitude: 35.0,
            CenterLongitude: 51.0,
            RadiusMeters: 500,
            PolygonVertices: []);

    private sealed record TelemetryPayload(
        string deviceId,
        DateTimeOffset timestamp,
        double latitude,
        double longitude,
        double speedKph,
        double headingDegrees,
        double altitudeMeters,
        double accuracyMeters,
        bool ignitionOn,
        long odometerMeters,
        long engineHoursSeconds,
        double batteryPercent);

    private sealed class FakeSecretService : ITrackingDeviceSecretService
    {
        public string GenerateSecret() => "secret";

        public string HashSecret(string plaintextSecret) => $"hash:{plaintextSecret}";

        public bool VerifySecret(string plaintextSecret, string secretHash) =>
            secretHash == HashSecret(plaintextSecret);
    }

    private sealed class InMemoryTrackingDeviceRepository(IEnumerable<TrackingDevice> devices)
        : ITrackingDeviceRepository
    {
        private readonly List<TrackingDevice> devices = devices.ToList();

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

    private sealed class InMemoryDeviceAssignmentRepository(IEnumerable<DeviceAssignment> assignments)
        : IDeviceAssignmentRepository
    {
        private readonly List<DeviceAssignment> assignments = assignments.ToList();

        public Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken)
        {
            assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DeviceAssignment?> GetByIdAsync(OrganizationId organizationId, DeviceAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.Id == assignmentId));

        public Task<DeviceAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId && assignment.IsActive));

        public Task<DeviceAssignment?> GetActiveByDeviceAsync(OrganizationId organizationId, TrackingDeviceId trackingDeviceId, CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment => assignment.OrganizationId == organizationId && assignment.TrackingDeviceId == trackingDeviceId && assignment.IsActive));

        public Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DeviceAssignment>>(assignments.Where(assignment => assignment.OrganizationId == organizationId && assignment.VehicleId == vehicleId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverAssignmentRepository : IDriverAssignmentRepository
    {
        public Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<DriverAssignment?> GetByIdAsync(OrganizationId organizationId, DriverAssignmentId assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult<DriverAssignment?>(null);

        public Task<DriverAssignment?> GetActiveByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult<DriverAssignment?>(null);

        public Task<DriverAssignment?> GetActiveByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult<DriverAssignment?>(null);

        public Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(OrganizationId organizationId, DriverId driverId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DriverAssignment>>([]);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryTelemetryRecordRepository(IEnumerable<TelemetryRecord>? records = null)
        : ITelemetryRecordRepository
    {
        public List<TelemetryRecord> Records { get; } = records?.ToList() ?? [];

        public Task AddAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
        {
            Records.Add(telemetryRecord);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByIdempotencyKeyAsync(OrganizationId organizationId, TrackingDeviceId trackingDeviceId, string idempotencyKey, CancellationToken cancellationToken) =>
            Task.FromResult(Records.Any(record =>
                record.OrganizationId == organizationId
                && record.TrackingDeviceId == trackingDeviceId
                && record.IdempotencyKey == idempotencyKey));

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(
                Records.Where(record => record.OrganizationId == organizationId && record.VehicleId == vehicleId).ToArray());

        public Task<IReadOnlyCollection<TelemetryRecord>> ListByVehicleTimeRangeAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TelemetryRecord>>(
                Records
                    .Where(record =>
                        record.OrganizationId == organizationId
                        && record.VehicleId == vehicleId
                        && record.DeviceTimestamp >= from
                        && record.DeviceTimestamp <= to)
                    .OrderBy(record => record.DeviceTimestamp)
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryLatestVehicleStateRepository(IEnumerable<LatestVehicleState>? states = null)
        : ILatestVehicleStateRepository
    {
        public List<LatestVehicleState> States { get; } = states?.ToList() ?? [];

        public Task<LatestVehicleState?> GetByVehicleAsync(OrganizationId organizationId, VehicleId vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(States.SingleOrDefault(state => state.OrganizationId == organizationId && state.VehicleId == vehicleId));

        public Task AddAsync(LatestVehicleState latestVehicleState, CancellationToken cancellationToken)
        {
            States.Add(latestVehicleState);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<LatestVehicleState>> ListByOrganizationAsync(OrganizationId organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LatestVehicleState>>(
                States.Where(state => state.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class CapturingLiveTrackingUpdatePublisher : ILiveTrackingUpdatePublisher
    {
        public List<LatestVehicleState> PublishedStates { get; } = [];

        public Task PublishVehicleStateUpdatedAsync(
            LatestVehicleState latestVehicleState,
            CancellationToken cancellationToken)
        {
            PublishedStates.Add(latestVehicleState);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingTripProcessor : ITripProcessor
    {
        public List<TripProcessingCall> Calls { get; } = [];

        public Exception? ExceptionToThrow { get; init; }

        public Task<Trip?> ApplyTelemetryAsync(
            TelemetryRecord telemetryRecord,
            DriverId? driverId,
            CancellationToken cancellationToken)
        {
            Calls.Add(new TripProcessingCall(telemetryRecord, driverId));
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.FromResult<Trip?>(null);
        }
    }

    private sealed class CapturingGeofenceProcessor : IGeofenceProcessor
    {
        public List<TelemetryRecord> Calls { get; } = [];

        public IReadOnlyCollection<GeofenceEvent> EventsToReturn { get; init; } = [];

        public Task<IReadOnlyCollection<GeofenceEvent>> ApplyTelemetryAsync(
            TelemetryRecord telemetryRecord,
            CancellationToken cancellationToken)
        {
            Calls.Add(telemetryRecord);
            return Task.FromResult(EventsToReturn);
        }
    }

    private sealed class CapturingGeofenceEventPublisher : IGeofenceEventPublisher
    {
        public List<GeofenceEvent> PublishedEvents { get; } = [];

        public Task PublishGeofenceEventsAsync(
            IReadOnlyCollection<GeofenceEvent> events,
            CancellationToken cancellationToken)
        {
            PublishedEvents.AddRange(events);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingGeofenceAlertCreator : IGeofenceAlertCreator
    {
        public List<GeofenceEvent> CreatedEvents { get; } = [];

        public Task CreateAlertsAsync(
            IReadOnlyCollection<GeofenceEvent> events,
            CancellationToken cancellationToken)
        {
            CreatedEvents.AddRange(events);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingOverspeedAlertCreator : IOverspeedAlertCreator
    {
        public List<TelemetryRecord> CreatedTelemetry { get; } = [];

        public Task CreateAlertAsync(TelemetryRecord telemetryRecord, CancellationToken cancellationToken)
        {
            CreatedTelemetry.Add(telemetryRecord);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingIdleAlertCreator : IIdleAlertCreator
    {
        public List<IdleAlertCall> Calls { get; } = [];

        public Task CreateAlertAsync(
            TelemetryRecord telemetryRecord,
            LatestVehicleState latestVehicleState,
            CancellationToken cancellationToken)
        {
            Calls.Add(new IdleAlertCall(telemetryRecord, latestVehicleState));
            return Task.CompletedTask;
        }
    }

    private sealed record IdleAlertCall(
        TelemetryRecord TelemetryRecord,
        LatestVehicleState LatestVehicleState);

    private sealed class CapturingOperationalTelemetryMetrics : IOperationalTelemetryMetrics
    {
        public List<TelemetryIngestionOutcomeSample> IngestionSamples { get; } = [];

        public List<TelemetryProcessingFailureSample> ProcessingFailureSamples { get; } = [];

        public void RecordHttpTelemetryIngestion(TelemetryIngestionOutcomeSample sample)
        {
            IngestionSamples.Add(sample);
        }

        public void RecordLiveTelemetryPublished(TelemetryLatencySample sample)
        {
        }

        public void RecordTelemetryProcessingFailure(TelemetryProcessingFailureSample sample)
        {
            ProcessingFailureSamples.Add(sample);
        }

        public TelemetryIngestionOutcomeSnapshot GetIngestionSnapshot() =>
            TelemetryIngestionOutcomeSnapshot.Empty;

        public TelemetryProcessingFailureSnapshot GetProcessingFailureSnapshot() =>
            TelemetryProcessingFailureSnapshot.Empty;

        public TelemetryLatencySnapshot GetSnapshot() => TelemetryLatencySnapshot.Empty;
    }

    private sealed class InMemoryGeofenceProcessingRepository(
        IReadOnlyCollection<ActiveGeofenceForProcessing> activeGeofences)
        : IGeofenceProcessingRepository
    {
        public List<GeofenceVehicleState> States { get; } = [];

        public List<GeofenceEvent> Events { get; } = [];

        public Task<IReadOnlyCollection<ActiveGeofenceForProcessing>> ListActiveForVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(activeGeofences);
        }

        public Task<GeofenceVehicleState?> GetStateAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(States.SingleOrDefault(state =>
                state.OrganizationId == organizationId
                && state.VehicleId == vehicleId
                && state.GeofenceId == geofenceId));
        }

        public Task AddStateAsync(GeofenceVehicleState state, CancellationToken cancellationToken)
        {
            States.Add(state);
            return Task.CompletedTask;
        }

        public Task AddEventAsync(GeofenceEvent geofenceEvent, CancellationToken cancellationToken)
        {
            Events.Add(geofenceEvent);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed record TripProcessingCall(TelemetryRecord TelemetryRecord, DriverId? DriverId);
}
