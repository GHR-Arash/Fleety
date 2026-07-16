using Fleety.Application.Authorization;

namespace Fleety.Application.Reports;

public sealed class VehicleActivityReportService(
    ICurrentOrganizationContext currentOrganization,
    IVehicleActivityReportRepository repository)
{
    private const int DefaultLimit = 500;
    private const int MaxLimit = 1000;

    public async Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
        VehicleActivityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessRequestedVehicleGroup(request.VehicleGroupId))
        {
            return [];
        }

        return await repository.ListAsync(
            new VehicleActivityReportQuery(
                currentOrganization.OrganizationId.Value,
                request.VehicleGroupId,
                request.From,
                request.To,
                NormalizeLimit(request.Limit),
                currentOrganization.VehicleGroupIds),
            cancellationToken);
    }

    public async Task<VehicleActivityCsvExportResult> ExportCsvAsync(
        VehicleActivityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await ListAsync(request, cancellationToken);
        var csv = VehicleActivityCsvExportService.BuildCsv(rows);
        var filename = $"fleety-vehicle-activity-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv";

        return new VehicleActivityCsvExportResult(filename, csv);
    }

    private bool CanAccessRequestedVehicleGroup(Guid? vehicleGroupId)
    {
        return vehicleGroupId is null
            || currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);
    }

    private static int NormalizeLimit(int? limit)
    {
        return Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
    }
}
