using Fleety.Application.Authorization;
using Fleety.Application.Trips;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;

namespace Fleety.Application.Tests.Trips;

public sealed class TripCsvExportServiceTests
{
    [Fact]
    public void BuildCsv_WritesHeadersAndFormattedRows()
    {
        var tripId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var startedAt = new DateTimeOffset(2026, 7, 14, 10, 15, 30, TimeSpan.Zero);
        var endedAt = startedAt.AddMinutes(25);

        var csv = TripCsvExportService.BuildCsv([
            new TripSummaryDto(
                tripId,
                Guid.NewGuid(),
                new TripVehicleSummaryDto(vehicleId, groupId, "TRIP-1"),
                new TripDriverSummaryDto(driverId, "Driver One"),
                TripStatuses.Completed,
                startedAt,
                endedAt,
                endedAt,
                1234.5678,
                4,
                1500.25)
        ]);

        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("TripId,VehicleId,VehicleGroupId,PlateNumber,DriverId,DriverName,Status,StartedAt,EndedAt,LastTelemetryAt,DurationSeconds,DistanceMeters,RoutePointCount", lines[0]);
        Assert.Contains(tripId.ToString(), lines[1]);
        Assert.Contains("TRIP-1", lines[1]);
        Assert.Contains("2026-07-14T10:15:30.0000000+00:00", lines[1]);
        Assert.Contains("1500.25", lines[1]);
        Assert.Contains("1234.568", lines[1]);
    }

    [Fact]
    public void BuildCsv_EscapesSpecialCellsAndFormulaPrefixes()
    {
        var csv = TripCsvExportService.BuildCsv([
            new TripSummaryDto(
                Guid.NewGuid(),
                Guid.NewGuid(),
                new TripVehicleSummaryDto(Guid.NewGuid(), Guid.NewGuid(), "=SUM(1,2)"),
                new TripDriverSummaryDto(Guid.NewGuid(), "Driver \"Quoted\"\nName"),
                TripStatuses.Active,
                DateTimeOffset.UnixEpoch,
                null,
                DateTimeOffset.UnixEpoch,
                0,
                0,
                0)
        ]);

        Assert.Contains("\"'=SUM(1,2)\"", csv);
        Assert.Contains("\"Driver \"\"Quoted\"\"", csv);
    }

    [Fact]
    public void BuildCsv_LeavesOptionalDriverCellsEmpty()
    {
        var csv = TripCsvExportService.BuildCsv([
            new TripSummaryDto(
                Guid.NewGuid(),
                Guid.NewGuid(),
                new TripVehicleSummaryDto(Guid.NewGuid(), Guid.NewGuid(), "TRIP-2"),
                null,
                TripStatuses.Completed,
                DateTimeOffset.UnixEpoch,
                null,
                DateTimeOffset.UnixEpoch,
                0,
                0,
                0)
        ]);

        var line = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.Contains(",TRIP-2,,,Completed,", line);
    }

    [Fact]
    public async Task ExportAsync_ReusesAuthorizedTripList()
    {
        var organizationId = OrganizationId.New();
        var allowedGroupId = Guid.NewGuid();
        var blockedGroupId = Guid.NewGuid();
        var repository = new InMemoryTripHistoryRepository([
            NewTripRow(organizationId.Value, allowedGroupId, "ALLOW"),
            NewTripRow(organizationId.Value, blockedGroupId, "BLOCK")
        ]);
        var history = new TripHistoryService(
            new TestOrganizationContext(organizationId, [allowedGroupId]),
            repository);
        var exporter = new TripCsvExportService(history);

        var result = await exporter.ExportAsync(new(null, null, null, null, null, null, null));

        Assert.EndsWith(".csv", result.FileName, StringComparison.Ordinal);
        Assert.Contains("ALLOW", result.Content);
        Assert.DoesNotContain("BLOCK", result.Content);
    }

    [Fact]
    public async Task ExportAsync_ReturnsHeaderOnlyCsvForNoRows()
    {
        var organizationId = OrganizationId.New();
        var history = new TripHistoryService(
            new TestOrganizationContext(organizationId),
            new InMemoryTripHistoryRepository([]));
        var exporter = new TripCsvExportService(history);

        var result = await exporter.ExportAsync(new(null, null, null, null, null, null, null));

        var lines = result.Content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.StartsWith("TripId,VehicleId,VehicleGroupId", lines[0], StringComparison.Ordinal);
    }

    private static TripHistoryReadModel NewTripRow(
        Guid organizationId,
        Guid vehicleGroupId,
        string plateNumber)
    {
        var startedAt = new DateTimeOffset(2026, 7, 14, 10, 0, 0, TimeSpan.Zero);
        var endedAt = startedAt.AddMinutes(20);

        return new TripHistoryReadModel(
            Guid.NewGuid(),
            organizationId,
            Guid.NewGuid(),
            vehicleGroupId,
            plateNumber,
            Guid.NewGuid(),
            "Driver One",
            TripStatuses.Completed,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            startedAt,
            endedAt,
            endedAt,
            1200,
            3);
    }

    private sealed class TestOrganizationContext(
        OrganizationId organizationId,
        IReadOnlyCollection<Guid>? vehicleGroupIds = null)
        : ICurrentOrganizationContext
    {
        public OrganizationId OrganizationId { get; } = organizationId;

        public UserId UserId { get; } = UserId.New();

        public IReadOnlyCollection<string> Roles { get; } = [FleetyRoles.Dispatcher];

        public IReadOnlyCollection<Guid> VehicleGroupIds { get; } = vehicleGroupIds ?? [];
    }

    private sealed class InMemoryTripHistoryRepository(IEnumerable<TripHistoryReadModel> trips)
        : ITripHistoryRepository
    {
        private readonly List<TripHistoryReadModel> trips = trips.ToList();

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            var rows = trips
                .Where(trip => trip.OrganizationId == query.OrganizationId)
                .Where(trip => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(trip.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TripHistoryReadModel>>(rows);
        }

        public Task<TripHistoryReadModel?> GetAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.TripId == tripId));
        }

        public Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TripRoutePointDto>>([]);
        }
    }
}
