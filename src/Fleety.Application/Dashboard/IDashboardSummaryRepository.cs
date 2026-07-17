namespace Fleety.Application.Dashboard;

public interface IDashboardSummaryRepository
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        DashboardSummaryQuery query,
        CancellationToken cancellationToken);
}
