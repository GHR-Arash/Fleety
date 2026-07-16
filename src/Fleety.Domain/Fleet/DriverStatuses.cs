namespace Fleety.Domain.Fleet;

public static class DriverStatuses
{
    public const string Active = "Active";
    public const string Suspended = "Suspended";
    public const string Archived = "Archived";

    public static readonly IReadOnlyCollection<string> AssignableStatuses =
    [
        Active,
        Suspended
    ];
}
