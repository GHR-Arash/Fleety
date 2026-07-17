namespace Fleety.Application.Auditing;

public static class AuditActions
{
    public const string VehicleGroupCreated = "VehicleGroup.Created";
    public const string VehicleGroupUpdated = "VehicleGroup.Updated";
    public const string VehicleCreated = "Vehicle.Created";
    public const string VehicleUpdated = "Vehicle.Updated";
    public const string VehicleArchived = "Vehicle.Archived";
    public const string DriverCreated = "Driver.Created";
    public const string DriverUpdated = "Driver.Updated";
    public const string DriverStatusChanged = "Driver.StatusChanged";
    public const string DriverArchived = "Driver.Archived";
    public const string TrackingDeviceCreated = "TrackingDevice.Created";
    public const string TrackingDeviceStatusChanged = "TrackingDevice.StatusChanged";
    public const string TrackingDeviceSecretRotated = "TrackingDevice.SecretRotated";
    public const string DriverAssignmentCreated = "DriverAssignment.Created";
    public const string DriverAssignmentEnded = "DriverAssignment.Ended";
    public const string DeviceAssignmentCreated = "DeviceAssignment.Created";
    public const string DeviceAssignmentEnded = "DeviceAssignment.Ended";
    public const string TripRecalculationRequested = "Trip.RecalculationRequested";
    public const string AlertAcknowledged = "Alert.Acknowledged";
    public const string AlertResolved = "Alert.Resolved";
    public const string AlertAssigned = "Alert.Assigned";
    public const string AlertUnassigned = "Alert.Unassigned";
    public const string AlertNoteAdded = "Alert.NoteAdded";
    public const string AlertEscalated = "Alert.Escalated";
    public const string OrganizationUserCreated = "OrganizationUser.Created";
    public const string OrganizationUserUpdated = "OrganizationUser.Updated";
    public const string OrganizationUserStatusChanged = "OrganizationUser.StatusChanged";
    public const string OrganizationUserRolesChanged = "OrganizationUser.RolesChanged";
    public const string OrganizationUserVehicleGroupsChanged = "OrganizationUser.VehicleGroupsChanged";
    public const string OrganizationUserPasswordReset = "OrganizationUser.PasswordReset";
    public const string AccountPasswordChanged = "Account.PasswordChanged";
    public const string OrganizationUpdated = "Organization.Updated";
}
