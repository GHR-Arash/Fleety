using Fleety.Domain.Alerts;

namespace Fleety.Application.Alerts;

public interface IAlertNotificationWriter
{
    Task NotifyAlertCreatedAsync(Alert alert, CancellationToken cancellationToken);
}
