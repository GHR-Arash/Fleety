namespace Fleety.Domain.Alerts;

public readonly record struct AlertNoteId(Guid Value)
{
    public static AlertNoteId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
