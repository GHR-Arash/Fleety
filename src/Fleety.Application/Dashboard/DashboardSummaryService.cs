using Fleety.Application.Authorization;
using Fleety.Application.Maintenance;

namespace Fleety.Application.Dashboard;

public sealed class DashboardSummaryService(
    ICurrentOrganizationContext currentOrganization,
    IDashboardSummaryRepository repository,
    MaintenanceDueGenerationService dueGeneration)
{
    private static readonly TimeSpan DefaultWindow = TimeSpan.FromDays(1);

    /// <summary>
    /// Builds the current user's dashboard summary query with organization and group restrictions applied.
    /// </summary>
    public async Task<DashboardSummaryDto?> GetSummaryAsync(
        DashboardSummaryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessRequestedVehicleGroup(request.VehicleGroupId))
        {
            return null;
        }

        var evaluatedAt = DateTimeOffset.UtcNow;
        await dueGeneration.GenerateDueAsync(evaluatedAt, cancellationToken);

        var to = request.To ?? evaluatedAt;
        var from = request.From ?? to.Subtract(DefaultWindow);

        return await repository.GetSummaryAsync(
            new DashboardSummaryQuery(
                currentOrganization.OrganizationId.Value,
                request.VehicleGroupId,
                from,
                to,
                evaluatedAt,
                currentOrganization.VehicleGroupIds),
            cancellationToken);
    }

    private bool CanAccessRequestedVehicleGroup(Guid? vehicleGroupId) =>
        vehicleGroupId is null
        || currentOrganization.VehicleGroupIds.Count == 0
        || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value);
}
