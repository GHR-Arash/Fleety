using Fleety.Domain.Auditing;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Organizations;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Fleety.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Persistence;

public sealed class FleetyDbContext(DbContextOptions<FleetyDbContext> options)
    : IdentityDbContext<FleetyUser, FleetyRole, Guid>(options)
{
    public const string DefaultSchema = "fleety";

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<VehicleGroup> VehicleGroups => Set<VehicleGroup>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<TrackingDevice> TrackingDevices => Set<TrackingDevice>();

    public DbSet<DriverAssignment> DriverAssignments => Set<DriverAssignment>();

    public DbSet<DeviceAssignment> DeviceAssignments => Set<DeviceAssignment>();

    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();

    public DbSet<TelemetryRecord> TelemetryRecords => Set<TelemetryRecord>();

    public DbSet<LatestVehicleState> LatestVehicleStates => Set<LatestVehicleState>();

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<TripRoutePoint> TripRoutePoints => Set<TripRoutePoint>();

    public DbSet<Geofence> Geofences => Set<Geofence>();

    public DbSet<GeofenceVehicleGroupAssignment> GeofenceVehicleGroupAssignments =>
        Set<GeofenceVehicleGroupAssignment>();

    public DbSet<GeofencePolygonVertex> GeofencePolygonVertices => Set<GeofencePolygonVertex>();

    public DbSet<GeofenceEvent> GeofenceEvents => Set<GeofenceEvent>();

    public DbSet<GeofenceVehicleState> GeofenceVehicleStates => Set<GeofenceVehicleState>();

    public DbSet<Alert> Alerts => Set<Alert>();

    public DbSet<AlertNote> AlertNotes => Set<AlertNote>();

    public DbSet<AlertNotification> AlertNotifications => Set<AlertNotification>();

    public DbSet<AlertRule> AlertRules => Set<AlertRule>();

    public DbSet<AlertRuleVehicleGroupAssignment> AlertRuleVehicleGroupAssignments =>
        Set<AlertRuleVehicleGroupAssignment>();

    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();

    public DbSet<MaintenancePlanVehicleGroupAssignment> MaintenancePlanVehicleGroupAssignments =>
        Set<MaintenancePlanVehicleGroupAssignment>();

    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(DefaultSchema);

        modelBuilder.Entity<Organization>(builder =>
        {
            builder.ToTable("organizations");

            builder.HasKey(organization => organization.Id);

            builder.Property(organization => organization.Id)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(organization => organization.Name)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(organization => organization.DefaultTimezone)
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(organization => organization.Status)
                .HasMaxLength(40)
                .IsRequired();
        });

        modelBuilder.Entity<FleetyUser>(builder =>
        {
            builder.ToTable("users");
            builder.Property(user => user.DisplayName).HasMaxLength(200);
            builder.HasIndex(user => user.OrganizationId);
        });

        modelBuilder.Entity<FleetyRole>().ToTable("roles");

        modelBuilder.Entity<VehicleGroup>(builder =>
        {
            builder.ToTable("vehicle_groups");

            builder.HasKey(vehicleGroup => vehicleGroup.Id);

            builder.Property(vehicleGroup => vehicleGroup.Id)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.Property(vehicleGroup => vehicleGroup.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(vehicleGroup => vehicleGroup.Name)
                .HasMaxLength(VehicleGroup.NameMaxLength)
                .IsRequired();

            builder.Property(vehicleGroup => vehicleGroup.Description)
                .HasMaxLength(VehicleGroup.DescriptionMaxLength);

            builder.Property(vehicleGroup => vehicleGroup.Status)
                .HasMaxLength(40)
                .IsRequired();

            builder.HasIndex(vehicleGroup => new
            {
                vehicleGroup.OrganizationId,
                vehicleGroup.Name
            });
        });

        modelBuilder.Entity<Vehicle>(builder =>
        {
            builder.ToTable("vehicles");

            builder.HasKey(vehicle => vehicle.Id);

            builder.Property(vehicle => vehicle.Id)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(vehicle => vehicle.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(vehicle => vehicle.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.Property(vehicle => vehicle.PlateNumber)
                .HasMaxLength(Vehicle.PlateNumberMaxLength)
                .IsRequired();

            builder.Property(vehicle => vehicle.Vin)
                .HasMaxLength(Vehicle.VinMaxLength);

            builder.Property(vehicle => vehicle.Manufacturer)
                .HasMaxLength(Vehicle.ManufacturerMaxLength);

            builder.Property(vehicle => vehicle.Model)
                .HasMaxLength(Vehicle.ModelMaxLength);

            builder.Property(vehicle => vehicle.Type)
                .HasMaxLength(Vehicle.TypeMaxLength);

            builder.Property(vehicle => vehicle.FuelType)
                .HasMaxLength(Vehicle.FuelTypeMaxLength);

            builder.Property(vehicle => vehicle.Odometer)
                .HasPrecision(18, 2);

            builder.Property(vehicle => vehicle.EngineHours)
                .HasPrecision(18, 2);

            builder.Property(vehicle => vehicle.Status)
                .HasMaxLength(40)
                .IsRequired();

            builder.HasIndex(vehicle => new
            {
                vehicle.OrganizationId,
                vehicle.PlateNumber,
                vehicle.Status
            });

            builder.HasIndex(vehicle => new
            {
                vehicle.OrganizationId,
                vehicle.VehicleGroupId
            });
        });

        modelBuilder.Entity<Driver>(builder =>
        {
            builder.ToTable("drivers");

            builder.HasKey(driver => driver.Id);

            builder.Property(driver => driver.Id)
                .HasConversion(
                    driverId => driverId.Value,
                    value => new DriverId(value));

            builder.Property(driver => driver.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(driver => driver.DisplayName)
                .HasMaxLength(Driver.DisplayNameMaxLength)
                .IsRequired();

            builder.Property(driver => driver.Email)
                .HasMaxLength(Driver.EmailMaxLength);

            builder.Property(driver => driver.PhoneNumber)
                .HasMaxLength(Driver.PhoneNumberMaxLength);

            builder.Property(driver => driver.LicenseNumber)
                .HasMaxLength(Driver.LicenseNumberMaxLength);

            builder.Property(driver => driver.Status)
                .HasMaxLength(40)
                .IsRequired();

            builder.HasIndex(driver => new
            {
                driver.OrganizationId,
                driver.Status
            });

            builder.HasIndex(driver => new
            {
                driver.OrganizationId,
                driver.DisplayName
            });
        });

        modelBuilder.Entity<TrackingDevice>(builder =>
        {
            builder.ToTable("tracking_devices");

            builder.HasKey(device => device.Id);

            builder.Property(device => device.Id)
                .HasConversion(
                    deviceId => deviceId.Value,
                    value => new TrackingDeviceId(value));

            builder.Property(device => device.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(device => device.ExternalDeviceId)
                .HasMaxLength(TrackingDevice.ExternalDeviceIdMaxLength)
                .IsRequired();

            builder.Property(device => device.Protocol)
                .HasMaxLength(TrackingDevice.ProtocolMaxLength)
                .IsRequired();

            builder.Property(device => device.SecretHash)
                .HasMaxLength(TrackingDevice.SecretHashMaxLength)
                .IsRequired();

            builder.Property(device => device.Status)
                .HasMaxLength(40)
                .IsRequired();

            builder.HasIndex(device => new
            {
                device.OrganizationId,
                device.Status
            });

            builder.HasIndex(device => new
            {
                device.OrganizationId,
                device.ExternalDeviceId,
                device.Status
            });
        });

        modelBuilder.Entity<DriverAssignment>(builder =>
        {
            builder.ToTable("driver_assignments");

            builder.HasKey(assignment => assignment.Id);

            builder.Property(assignment => assignment.Id)
                .HasConversion(
                    assignmentId => assignmentId.Value,
                    value => new DriverAssignmentId(value));

            builder.Property(assignment => assignment.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(assignment => assignment.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(assignment => assignment.DriverId)
                .HasConversion(
                    driverId => driverId.Value,
                    value => new DriverId(value));

            builder.Property(assignment => assignment.StartedAt)
                .IsRequired();

            builder.HasIndex(assignment => new
            {
                assignment.OrganizationId,
                assignment.VehicleId,
                assignment.EndedAt
            });

            builder.HasIndex(assignment => new
            {
                assignment.OrganizationId,
                assignment.DriverId,
                assignment.EndedAt
            });
        });

        modelBuilder.Entity<DeviceAssignment>(builder =>
        {
            builder.ToTable("device_assignments");

            builder.HasKey(assignment => assignment.Id);

            builder.Property(assignment => assignment.Id)
                .HasConversion(
                    assignmentId => assignmentId.Value,
                    value => new DeviceAssignmentId(value));

            builder.Property(assignment => assignment.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(assignment => assignment.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(assignment => assignment.TrackingDeviceId)
                .HasConversion(
                    trackingDeviceId => trackingDeviceId.Value,
                    value => new TrackingDeviceId(value));

            builder.Property(assignment => assignment.StartedAt)
                .IsRequired();

            builder.HasIndex(assignment => new
            {
                assignment.OrganizationId,
                assignment.VehicleId,
                assignment.EndedAt
            });

            builder.HasIndex(assignment => new
            {
                assignment.OrganizationId,
                assignment.TrackingDeviceId,
                assignment.EndedAt
            });
        });

        modelBuilder.Entity<AuditRecord>(builder =>
        {
            builder.ToTable("audit_records");

            builder.HasKey(record => record.Id);

            builder.Property(record => record.Id)
                .HasConversion(
                    auditRecordId => auditRecordId.Value,
                    value => new AuditRecordId(value));

            builder.Property(record => record.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(record => record.ActorUserId)
                .HasConversion(
                    userId => userId == null ? (Guid?)null : userId.Value.Value,
                    value => value == null ? null : new UserId(value.Value));

            builder.Property(record => record.Action)
                .HasMaxLength(AuditRecord.ActionMaxLength)
                .IsRequired();

            builder.Property(record => record.TargetType)
                .HasMaxLength(AuditRecord.TargetTypeMaxLength)
                .IsRequired();

            builder.Property(record => record.TargetId)
                .HasMaxLength(AuditRecord.TargetIdMaxLength)
                .IsRequired();

            builder.Property(record => record.OccurredAt)
                .IsRequired();

            builder.Property(record => record.MetadataJson)
                .HasColumnType("jsonb")
                .IsRequired();

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.OccurredAt
            });

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.TargetType,
                record.TargetId
            });
        });

        modelBuilder.Entity<TelemetryRecord>(builder =>
        {
            builder.ToTable("telemetry_records");

            builder.HasKey(record => record.Id);

            builder.Property(record => record.Id)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(record => record.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(record => record.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(record => record.TrackingDeviceId)
                .HasConversion(
                    trackingDeviceId => trackingDeviceId.Value,
                    value => new TrackingDeviceId(value));

            builder.Property(record => record.IdempotencyKey)
                .HasMaxLength(TelemetryRecord.IdempotencyKeyMaxLength)
                .IsRequired();

            builder.Property(record => record.DeviceTimestamp)
                .IsRequired();

            builder.Property(record => record.ReceivedAt)
                .IsRequired();

            builder.Property(record => record.RawPayloadRef)
                .HasMaxLength(TelemetryRecord.RawPayloadRefMaxLength);

            builder.Property(record => record.ValidationStatus)
                .HasMaxLength(TelemetryRecord.ValidationStatusMaxLength)
                .IsRequired();

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.TrackingDeviceId,
                record.IdempotencyKey
            }).IsUnique();

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.VehicleId,
                record.DeviceTimestamp
            });

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.TrackingDeviceId,
                record.DeviceTimestamp
            });
        });

        modelBuilder.Entity<LatestVehicleState>(builder =>
        {
            builder.ToTable("latest_vehicle_states");

            builder.HasKey(state => new
            {
                state.OrganizationId,
                state.VehicleId
            });

            builder.Property(state => state.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(state => state.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(state => state.LastTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(state => state.Status)
                .HasMaxLength(LatestVehicleState.StatusMaxLength)
                .IsRequired();

            builder.Property(state => state.DeviceTimestamp)
                .IsRequired();

            builder.Property(state => state.ReceivedAt)
                .IsRequired();

            builder.Property(state => state.UpdatedAt)
                .IsRequired();

            builder.Property(state => state.StatusChangedAt)
                .IsRequired();

            builder.HasIndex(state => new
            {
                state.OrganizationId,
                state.Status
            });

            builder.HasIndex(state => new
            {
                state.OrganizationId,
                state.UpdatedAt
            });
        });

        modelBuilder.Entity<Trip>(builder =>
        {
            builder.ToTable("trips");

            builder.HasKey(trip => trip.Id);

            builder.Property(trip => trip.Id)
                .HasConversion(
                    tripId => tripId.Value,
                    value => new TripId(value));

            builder.Property(trip => trip.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(trip => trip.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(trip => trip.DriverId)
                .HasConversion(
                    driverId => driverId.HasValue ? driverId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new DriverId(value.Value) : null);

            builder.Property(trip => trip.StartTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(trip => trip.EndTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.HasValue ? telemetryRecordId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new TelemetryRecordId(value.Value) : null);

            builder.Property(trip => trip.LastTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(trip => trip.StartedAt)
                .IsRequired();

            builder.Property(trip => trip.LastTelemetryAt)
                .IsRequired();

            builder.Property(trip => trip.LastMovementAt)
                .IsRequired();

            builder.Property(trip => trip.Status)
                .HasMaxLength(Trip.StatusMaxLength)
                .IsRequired();

            builder.HasMany(trip => trip.RoutePoints)
                .WithOne()
                .HasForeignKey(point => point.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(trip => trip.RoutePoints)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(trip => new
            {
                trip.OrganizationId,
                trip.VehicleId,
                trip.EndedAt
            });

            builder.HasIndex(trip => new
            {
                trip.OrganizationId,
                trip.StartedAt
            });

            builder.HasIndex(trip => new
            {
                trip.OrganizationId,
                trip.DriverId,
                trip.StartedAt
            });
        });

        modelBuilder.Entity<TripRoutePoint>(builder =>
        {
            builder.ToTable("trip_route_points");

            builder.HasKey(point => point.Id);

            builder.Property(point => point.Id)
                .HasConversion(
                    pointId => pointId.Value,
                    value => new TripRoutePointId(value));

            builder.Property(point => point.TripId)
                .HasConversion(
                    tripId => tripId.Value,
                    value => new TripId(value));

            builder.Property(point => point.SourceTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(point => point.Timestamp)
                .IsRequired();

            builder.Property(point => point.Sequence)
                .IsRequired();

            builder.HasIndex(point => new
            {
                point.TripId,
                point.SourceTelemetryRecordId
            }).IsUnique();

            builder.HasIndex(point => new
            {
                point.TripId,
                point.Sequence
            }).IsUnique();
        });

        modelBuilder.Entity<Geofence>(builder =>
        {
            builder.ToTable("geofences");

            builder.HasKey(geofence => geofence.Id);

            builder.Property(geofence => geofence.Id)
                .HasConversion(
                    geofenceId => geofenceId.Value,
                    value => new GeofenceId(value));

            builder.Property(geofence => geofence.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(geofence => geofence.Name)
                .HasMaxLength(Geofence.NameMaxLength)
                .IsRequired();

            builder.Property(geofence => geofence.Category)
                .HasMaxLength(Geofence.CategoryMaxLength)
                .IsRequired();

            builder.Property(geofence => geofence.ShapeType)
                .HasMaxLength(40)
                .IsRequired();

            builder.Property(geofence => geofence.Status)
                .HasMaxLength(40)
                .IsRequired();

            builder.HasMany(geofence => geofence.VehicleGroupAssignments)
                .WithOne()
                .HasForeignKey(assignment => assignment.GeofenceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(geofence => geofence.VehicleGroupAssignments)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasMany(geofence => geofence.PolygonVertices)
                .WithOne()
                .HasForeignKey(vertex => vertex.GeofenceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(geofence => geofence.PolygonVertices)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(geofence => new
            {
                geofence.OrganizationId,
                geofence.Status
            });

            builder.HasIndex(geofence => new
            {
                geofence.OrganizationId,
                geofence.Name
            });
        });

        modelBuilder.Entity<GeofenceVehicleGroupAssignment>(builder =>
        {
            builder.ToTable("geofence_vehicle_group_assignments");

            builder.HasKey(assignment => new
            {
                assignment.GeofenceId,
                assignment.VehicleGroupId
            });

            builder.Property(assignment => assignment.GeofenceId)
                .HasConversion(
                    geofenceId => geofenceId.Value,
                    value => new GeofenceId(value));

            builder.Property(assignment => assignment.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.HasIndex(assignment => assignment.VehicleGroupId);
        });

        modelBuilder.Entity<GeofencePolygonVertex>(builder =>
        {
            builder.ToTable("geofence_polygon_vertices");

            builder.HasKey(vertex => new
            {
                vertex.GeofenceId,
                vertex.Sequence
            });

            builder.Property(vertex => vertex.GeofenceId)
                .HasConversion(
                    geofenceId => geofenceId.Value,
                    value => new GeofenceId(value));

            builder.HasIndex(vertex => vertex.GeofenceId);
        });

        modelBuilder.Entity<GeofenceEvent>(builder =>
        {
            builder.ToTable("geofence_events");

            builder.HasKey(geofenceEvent => geofenceEvent.Id);

            builder.Property(geofenceEvent => geofenceEvent.Id)
                .HasConversion(
                    geofenceEventId => geofenceEventId.Value,
                    value => new GeofenceEventId(value));

            builder.Property(geofenceEvent => geofenceEvent.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(geofenceEvent => geofenceEvent.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(geofenceEvent => geofenceEvent.GeofenceId)
                .HasConversion(
                    geofenceId => geofenceId.Value,
                    value => new GeofenceId(value));

            builder.Property(geofenceEvent => geofenceEvent.SourceTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(geofenceEvent => geofenceEvent.EventType)
                .HasMaxLength(GeofenceEvent.EventTypeMaxLength)
                .IsRequired();

            builder.HasIndex(geofenceEvent => new
            {
                geofenceEvent.OrganizationId,
                geofenceEvent.GeofenceId,
                geofenceEvent.OccurredAt
            });

            builder.HasIndex(geofenceEvent => new
            {
                geofenceEvent.OrganizationId,
                geofenceEvent.VehicleId,
                geofenceEvent.OccurredAt
            });
        });

        modelBuilder.Entity<GeofenceVehicleState>(builder =>
        {
            builder.ToTable("geofence_vehicle_states");

            builder.HasKey(state => new
            {
                state.OrganizationId,
                state.VehicleId,
                state.GeofenceId
            });

            builder.Property(state => state.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(state => state.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(state => state.GeofenceId)
                .HasConversion(
                    geofenceId => geofenceId.Value,
                    value => new GeofenceId(value));

            builder.Property(state => state.LastTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.Value,
                    value => new TelemetryRecordId(value));

            builder.Property(state => state.PendingTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.HasValue ? telemetryRecordId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new TelemetryRecordId(value.Value) : null);

            builder.HasIndex(state => new
            {
                state.OrganizationId,
                state.GeofenceId,
                state.LastTelemetryAt
            });
        });

        modelBuilder.Entity<Alert>(builder =>
        {
            builder.ToTable("alerts");

            builder.HasKey(alert => alert.Id);

            builder.Property(alert => alert.Id)
                .HasConversion(
                    alertId => alertId.Value,
                    value => new AlertId(value));

            builder.Property(alert => alert.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(alert => alert.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(alert => alert.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.Property(alert => alert.AlertRuleId)
                .HasConversion(
                    alertRuleId => alertRuleId.HasValue ? alertRuleId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new AlertRuleId(value.Value) : null);

            builder.Property(alert => alert.GeofenceId)
                .HasConversion(
                    geofenceId => geofenceId.HasValue ? geofenceId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new GeofenceId(value.Value) : null);

            builder.Property(alert => alert.SourceTelemetryRecordId)
                .HasConversion(
                    telemetryRecordId => telemetryRecordId.HasValue ? telemetryRecordId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new TelemetryRecordId(value.Value) : null);

            builder.Property(alert => alert.SourceType)
                .HasMaxLength(Alert.SourceTypeMaxLength)
                .IsRequired();

            builder.Property(alert => alert.Title)
                .HasMaxLength(Alert.TitleMaxLength)
                .IsRequired();

            builder.Property(alert => alert.Severity)
                .HasMaxLength(Alert.SeverityMaxLength)
                .IsRequired();

            builder.Property(alert => alert.Status)
                .HasMaxLength(Alert.StatusMaxLength)
                .IsRequired();

            builder.Property(alert => alert.AcknowledgedByUserId)
                .HasConversion(
                    userId => userId.HasValue ? userId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new UserId(value.Value) : null);

            builder.Property(alert => alert.ResolvedByUserId)
                .HasConversion(
                    userId => userId.HasValue ? userId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new UserId(value.Value) : null);

            builder.Property(alert => alert.AssignedToUserId)
                .HasConversion(
                    userId => userId.HasValue ? userId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new UserId(value.Value) : null);

            builder.Property(alert => alert.EscalatedByUserId)
                .HasConversion(
                    userId => userId.HasValue ? userId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new UserId(value.Value) : null);

            builder.HasMany(alert => alert.Notes)
                .WithOne()
                .HasForeignKey(note => note.AlertId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(alert => alert.Notes)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(alert => new
            {
                alert.OrganizationId,
                alert.SourceType,
                alert.SourceEventId
            }).IsUnique();

            builder.HasIndex(alert => new
            {
                alert.OrganizationId,
                alert.Status,
                alert.OccurredAt
            });

            builder.HasIndex(alert => new
            {
                alert.OrganizationId,
                alert.EscalationLevel,
                alert.Status
            });

            builder.HasIndex(alert => new
            {
                alert.OrganizationId,
                alert.VehicleGroupId,
                alert.Status
            });

            builder.HasIndex(alert => new
            {
                alert.OrganizationId,
                alert.AlertRuleId,
                alert.VehicleId,
                alert.GeofenceId,
                alert.SourceType,
                alert.Status,
                alert.OccurredAt
            });
        });

        modelBuilder.Entity<AlertNote>(builder =>
        {
            builder.ToTable("alert_notes");

            builder.HasKey(note => note.Id);

            builder.Property(note => note.Id)
                .HasConversion(
                    alertNoteId => alertNoteId.Value,
                    value => new AlertNoteId(value));

            builder.Property(note => note.AlertId)
                .HasConversion(
                    alertId => alertId.Value,
                    value => new AlertId(value));

            builder.Property(note => note.AuthorUserId)
                .HasConversion(
                    userId => userId.Value,
                    value => new UserId(value));

            builder.Property(note => note.Body)
                .HasMaxLength(AlertNote.BodyMaxLength)
                .IsRequired();

            builder.Property(note => note.CreatedAt)
                .IsRequired();

            builder.HasIndex(note => new
            {
                note.AlertId,
                note.CreatedAt
            });
        });

        modelBuilder.Entity<AlertNotification>(builder =>
        {
            builder.ToTable("alert_notifications");

            builder.HasKey(notification => notification.Id);

            builder.Property(notification => notification.Id)
                .HasConversion(
                    notificationId => notificationId.Value,
                    value => new AlertNotificationId(value));

            builder.Property(notification => notification.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(notification => notification.AlertId)
                .HasConversion(
                    alertId => alertId.Value,
                    value => new AlertId(value));

            builder.Property(notification => notification.RecipientUserId)
                .HasConversion(
                    userId => userId.HasValue ? userId.Value.Value : (Guid?)null,
                    value => value.HasValue ? new UserId(value.Value) : null);

            builder.Property(notification => notification.Title)
                .HasMaxLength(AlertNotification.TitleMaxLength)
                .IsRequired();

            builder.Property(notification => notification.Body)
                .HasMaxLength(AlertNotification.BodyMaxLength)
                .IsRequired();

            builder.Property(notification => notification.Status)
                .HasMaxLength(AlertNotification.StatusMaxLength)
                .IsRequired();

            builder.Property(notification => notification.CreatedAt)
                .IsRequired();

            builder.HasIndex(notification => new
            {
                notification.OrganizationId,
                notification.Status,
                notification.CreatedAt
            });

            builder.HasIndex(notification => new
            {
                notification.OrganizationId,
                notification.RecipientUserId,
                notification.Status,
                notification.CreatedAt
            });
        });

        modelBuilder.Entity<AlertRule>(builder =>
        {
            builder.ToTable("alert_rules");

            builder.HasKey(alertRule => alertRule.Id);

            builder.Property(alertRule => alertRule.Id)
                .HasConversion(
                    alertRuleId => alertRuleId.Value,
                    value => new AlertRuleId(value));

            builder.Property(alertRule => alertRule.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(alertRule => alertRule.Name)
                .HasMaxLength(AlertRule.NameMaxLength)
                .IsRequired();

            builder.Property(alertRule => alertRule.RuleType)
                .HasMaxLength(AlertRule.RuleTypeMaxLength)
                .IsRequired();

            builder.Property(alertRule => alertRule.Severity)
                .HasMaxLength(AlertRule.SeverityMaxLength)
                .IsRequired();

            builder.Property(alertRule => alertRule.Status)
                .HasMaxLength(AlertRule.StatusMaxLength)
                .IsRequired();

            builder.Property(alertRule => alertRule.GeofenceEventMode)
                .HasMaxLength(AlertRule.GeofenceEventModeMaxLength)
                .IsRequired();

            builder.Property(alertRule => alertRule.SpeedThresholdKph);

            builder.Property(alertRule => alertRule.IdleThresholdSeconds);

            builder.Property(alertRule => alertRule.OfflineThresholdSeconds);

            builder.HasMany(alertRule => alertRule.VehicleGroupAssignments)
                .WithOne()
                .HasForeignKey(assignment => assignment.AlertRuleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(alertRule => alertRule.VehicleGroupAssignments)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(alertRule => new
            {
                alertRule.OrganizationId,
                alertRule.RuleType,
                alertRule.Status
            });

            builder.HasIndex(alertRule => new
            {
                alertRule.OrganizationId,
                alertRule.Name
            });
        });

        modelBuilder.Entity<AlertRuleVehicleGroupAssignment>(builder =>
        {
            builder.ToTable("alert_rule_vehicle_group_assignments");

            builder.HasKey(assignment => new
            {
                assignment.AlertRuleId,
                assignment.VehicleGroupId
            });

            builder.Property(assignment => assignment.AlertRuleId)
                .HasConversion(
                    alertRuleId => alertRuleId.Value,
                    value => new AlertRuleId(value));

            builder.Property(assignment => assignment.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.HasIndex(assignment => assignment.VehicleGroupId);
        });

        modelBuilder.Entity<MaintenancePlan>(builder =>
        {
            builder.ToTable("maintenance_plans");

            builder.HasKey(plan => plan.Id);

            builder.Property(plan => plan.Id)
                .HasConversion(
                    maintenancePlanId => maintenancePlanId.Value,
                    value => new MaintenancePlanId(value));

            builder.Property(plan => plan.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(plan => plan.Name)
                .HasMaxLength(MaintenancePlan.NameMaxLength)
                .IsRequired();

            builder.Property(plan => plan.Description)
                .HasMaxLength(MaintenancePlan.DescriptionMaxLength);

            builder.Property(plan => plan.IntervalOdometerMeters)
                .HasPrecision(18, 2);

            builder.Property(plan => plan.IntervalEngineHours)
                .HasPrecision(18, 2);

            builder.Property(plan => plan.NextDueOdometerMeters)
                .HasPrecision(18, 2);

            builder.Property(plan => plan.NextDueEngineHours)
                .HasPrecision(18, 2);

            builder.Property(plan => plan.Status)
                .HasMaxLength(MaintenancePlan.StatusMaxLength)
                .IsRequired();

            builder.HasMany(plan => plan.VehicleGroupAssignments)
                .WithOne()
                .HasForeignKey(assignment => assignment.MaintenancePlanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(plan => plan.VehicleGroupAssignments)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(plan => new
            {
                plan.OrganizationId,
                plan.Status
            });

            builder.HasIndex(plan => new
            {
                plan.OrganizationId,
                plan.Name
            });
        });

        modelBuilder.Entity<MaintenancePlanVehicleGroupAssignment>(builder =>
        {
            builder.ToTable("maintenance_plan_vehicle_group_assignments");

            builder.HasKey(assignment => new
            {
                assignment.MaintenancePlanId,
                assignment.VehicleGroupId
            });

            builder.Property(assignment => assignment.MaintenancePlanId)
                .HasConversion(
                    maintenancePlanId => maintenancePlanId.Value,
                    value => new MaintenancePlanId(value));

            builder.Property(assignment => assignment.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.HasIndex(assignment => assignment.VehicleGroupId);
        });

        modelBuilder.Entity<MaintenanceRecord>(builder =>
        {
            builder.ToTable("maintenance_records");

            builder.HasKey(record => record.Id);

            builder.Property(record => record.Id)
                .HasConversion(
                    maintenanceRecordId => maintenanceRecordId.Value,
                    value => new MaintenanceRecordId(value));

            builder.Property(record => record.OrganizationId)
                .HasConversion(
                    organizationId => organizationId.Value,
                    value => new OrganizationId(value));

            builder.Property(record => record.MaintenancePlanId)
                .HasConversion(
                    maintenancePlanId => maintenancePlanId.Value,
                    value => new MaintenancePlanId(value));

            builder.Property(record => record.VehicleId)
                .HasConversion(
                    vehicleId => vehicleId.Value,
                    value => new VehicleId(value));

            builder.Property(record => record.VehicleGroupId)
                .HasConversion(
                    vehicleGroupId => vehicleGroupId.Value,
                    value => new VehicleGroupId(value));

            builder.Property(record => record.CompletedOdometerMeters)
                .HasPrecision(18, 2);

            builder.Property(record => record.CompletedEngineHours)
                .HasPrecision(18, 2);

            builder.Property(record => record.CostAmount)
                .HasPrecision(18, 2);

            builder.Property(record => record.Notes)
                .HasMaxLength(MaintenanceRecord.NotesMaxLength);

            builder.Property(record => record.Status)
                .HasMaxLength(MaintenanceRecord.StatusMaxLength)
                .IsRequired();

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.Status,
                record.ScheduledAt
            });

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.VehicleGroupId,
                record.Status
            });

            builder.HasIndex(record => new
            {
                record.OrganizationId,
                record.MaintenancePlanId
            });

            builder.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(record => record.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<MaintenancePlan>()
                .WithMany()
                .HasForeignKey(record => record.MaintenancePlanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Vehicle>()
                .WithMany()
                .HasForeignKey(record => record.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<VehicleGroup>()
                .WithMany()
                .HasForeignKey(record => record.VehicleGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
