namespace Fleety.Application.Alerts;

public interface IAlertReadRepository
{
    Task<IReadOnlyCollection<AlertReadModel>> ListAsync(
        AlertListQuery query,
        CancellationToken cancellationToken);

    Task<AlertReadModel?> GetAsync(
        Guid organizationId,
        Guid alertId,
        CancellationToken cancellationToken);
}
