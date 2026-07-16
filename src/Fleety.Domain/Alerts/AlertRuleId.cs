namespace Fleety.Domain.Alerts;

public readonly record struct AlertRuleId(Guid Value)
{
    public static AlertRuleId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
