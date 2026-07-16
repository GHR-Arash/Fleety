namespace Fleety.Application.Authorization;

public static class FleetyRoles
{
    public const string OrganizationAdministrator = "Organization Administrator";
    public const string FleetManager = "Fleet Manager";
    public const string Dispatcher = "Dispatcher";
    public const string MaintenanceManager = "Maintenance Manager";
    public const string Driver = "Driver";
    public const string ReadOnlyViewer = "Read-Only Viewer";

    public static IReadOnlyCollection<string> All { get; } =
    [
        OrganizationAdministrator,
        FleetManager,
        Dispatcher,
        MaintenanceManager,
        Driver,
        ReadOnlyViewer
    ];
}
