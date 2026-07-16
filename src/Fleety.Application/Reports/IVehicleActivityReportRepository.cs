namespace Fleety.Application.Reports;

public interface IVehicleActivityReportRepository
{
    Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
        VehicleActivityReportQuery query,
        CancellationToken cancellationToken);
}
