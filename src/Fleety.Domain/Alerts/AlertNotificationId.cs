namespace Fleety.Domain.Alerts;

public readonly record struct AlertNotificationId(Guid Value)
{
    public static AlertNotificationId New() => new(Guid.NewGuid());
}
