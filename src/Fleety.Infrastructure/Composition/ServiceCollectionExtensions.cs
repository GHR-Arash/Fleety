using Fleety.Application.Auditing;
using Fleety.Application.Alerts;
using Fleety.Application.Dashboard;
using Fleety.Application.Fleet;
using Fleety.Application.Geofences;
using Fleety.Application.Identity;
using Fleety.Application.LiveTracking;
using Fleety.Application.Maintenance;
using Fleety.Application.Reports;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Infrastructure.Auditing;
using Fleety.Infrastructure.Alerts;
using Fleety.Infrastructure.Dashboard;
using Fleety.Infrastructure.Fleet;
using Fleety.Infrastructure.Geofences;
using Fleety.Infrastructure.Identity;
using Fleety.Infrastructure.LiveTracking;
using Fleety.Infrastructure.Maintenance;
using Fleety.Infrastructure.Persistence;
using Fleety.Infrastructure.Reports;
using Fleety.Infrastructure.Telemetry;
using Fleety.Infrastructure.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Fleety.Infrastructure.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFleetyInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<FleetyDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    "__EFMigrationsHistory",
                    FleetyDbContext.DefaultSchema));
        });

        services
            .AddIdentityCore<FleetyUser>()
            .AddRoles<FleetyRole>()
            .AddEntityFrameworkStores<FleetyDbContext>();

        services.AddScoped<IUserClaimsPrincipalFactory<FleetyUser>, FleetyUserClaimsPrincipalFactory>();
        services.AddScoped<IOrganizationUserRepository, OrganizationUserRepository>();
        services.AddScoped<IOrganizationSettingsRepository, OrganizationSettingsRepository>();

        services.AddScoped<IVehicleGroupRepository, VehicleGroupRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<ITrackingDeviceRepository, TrackingDeviceRepository>();
        services.AddScoped<IDriverAssignmentRepository, DriverAssignmentRepository>();
        services.AddScoped<IDeviceAssignmentRepository, DeviceAssignmentRepository>();
        services.AddScoped<ITrackingDeviceSecretService, TrackingDeviceSecretService>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<ITelemetryRecordRepository, TelemetryRecordRepository>();
        services.AddScoped<ILatestVehicleStateRepository, LatestVehicleStateRepository>();
        services.AddScoped<ILiveTrackingRepository, LiveTrackingRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<ITripHistoryRepository, TripHistoryRepository>();
        services.AddScoped<IVehicleActivityReportRepository, VehicleActivityReportRepository>();
        services.AddScoped<IDashboardSummaryRepository, DashboardSummaryRepository>();
        services.AddScoped<IMaintenancePlanRepository, MaintenancePlanRepository>();
        services.AddScoped<IMaintenanceRecordRepository, MaintenanceRecordRepository>();
        services.AddScoped<IGeofenceRepository, GeofenceRepository>();
        services.AddScoped<IGeofenceProcessingRepository, GeofenceProcessingRepository>();
        services.AddScoped<IGeofenceEventHistoryRepository, GeofenceEventHistoryRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IAlertReadRepository, AlertReadRepository>();
        services.AddScoped<IAlertRuleRepository, AlertRuleRepository>();
        services.AddScoped<IAlertAssigneeRepository, AlertAssigneeRepository>();
        services.AddScoped<IAlertNotificationRepository, AlertNotificationRepository>();

        return services;
    }
}
