using Fleety.Application.Authorization;
using Fleety.Application.Alerts;
using Fleety.Application.Dashboard;
using Fleety.Application.Fleet;
using Fleety.Application.Geofences;
using Fleety.Application.Identity;
using Fleety.Application.LiveTracking;
using Fleety.Application.Maintenance;
using Fleety.Application.Operations;
using Fleety.Application.Reports;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Infrastructure.Composition;
using Fleety.Infrastructure.Persistence;
using Fleety.Ingestion.Contracts;
using Fleety.Ingestion.Http;
using Fleety.Processing.Trips;
using Fleety.Processing.Alerts;
using Fleety.Processing.Geofences;
using Fleety.Processing.VehicleStates;
using Fleety.Web.Api;
using Fleety.Web.Authorization;
using Fleety.Web.Components;
using Fleety.Web.Development;
using Fleety.Web.Operations;
using Fleety.Web.Realtime;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddFleetyInfrastructure(
    builder.Configuration.GetConnectionString("Fleety")
    ?? throw new InvalidOperationException("Connection string 'Fleety' is required."));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentOrganizationContext, HttpCurrentOrganizationContext>();
builder.Services.AddScoped<VehicleGroupService>();
builder.Services.AddScoped<VehicleService>();
builder.Services.AddScoped<DriverService>();
builder.Services.AddScoped<TrackingDeviceService>();
builder.Services.AddScoped<DriverAssignmentService>();
builder.Services.AddScoped<DeviceAssignmentService>();
builder.Services.AddScoped<LiveTrackingService>();
builder.Services.AddScoped<TripHistoryService>();
builder.Services.AddScoped<TripCsvExportService>();
builder.Services.AddScoped<TripRecalculationService>();
builder.Services.AddScoped<VehicleActivityReportService>();
builder.Services.AddScoped<OperationalCsvExportService>();
builder.Services.AddScoped<GeofenceService>();
builder.Services.AddScoped<GeofenceEventHistoryService>();
builder.Services.AddScoped<GeofenceEventCsvExportService>();
builder.Services.AddScoped<AlertListService>();
builder.Services.AddScoped<AlertActionService>();
builder.Services.AddScoped<AlertAssigneeService>();
builder.Services.AddScoped<AlertNotificationService>();
builder.Services.AddScoped<IAlertNotificationWriter, AlertNotificationWriter>();
builder.Services.AddScoped<AlertRuleService>();
builder.Services.AddScoped<DashboardSummaryService>();
builder.Services.AddScoped<MaintenancePlanService>();
builder.Services.AddScoped<MaintenanceDueGenerationService>();
builder.Services.AddScoped<MaintenanceRecordService>();
builder.Services.AddScoped<OrganizationUserService>();
builder.Services.AddScoped<OrganizationSettingsService>();
builder.Services.AddScoped<OrganizationTimeZoneService>();
builder.Services.AddScoped<IOperationalHealthProbe, EfOperationalHealthProbe>();
builder.Services.AddSingleton<IOperationalTelemetryMetrics, InMemoryOperationalTelemetryMetrics>();
var telemetryIngestionRateLimitOptions = new TelemetryIngestionRateLimitOptions();
builder.Configuration
    .GetSection(TelemetryIngestionRateLimitOptions.SectionName)
    .Bind(telemetryIngestionRateLimitOptions);
telemetryIngestionRateLimitOptions.Normalize();
builder.Services.AddSingleton(telemetryIngestionRateLimitOptions);
builder.Services.AddSingleton<InMemoryTelemetryIngestionRateLimiter>();
builder.Services.AddScoped<HttpTelemetryValidator>();
builder.Services.AddScoped<HttpTelemetryIngestionService>();
builder.Services.AddSingleton(new VehicleStateProcessingOptions());
builder.Services.AddScoped<VehicleStateCalculator>();
builder.Services.AddScoped<ILatestVehicleStateProcessor, LatestVehicleStateProcessor>();
builder.Services.AddSingleton(new TripProcessingOptions());
builder.Services.AddScoped<ITripProcessor, TripProcessor>();
builder.Services.AddSingleton(new GeofenceProcessingOptions());
builder.Services.AddScoped<IGeofenceProcessor, GeofenceProcessor>();
builder.Services.AddScoped<IGeofenceAlertCreator, GeofenceAlertCreator>();
builder.Services.AddScoped<IOverspeedAlertCreator, OverspeedAlertCreator>();
builder.Services.AddScoped<IIdleAlertCreator, IdleAlertCreator>();
builder.Services.AddScoped<IOfflineAlertCreator, OfflineAlertCreator>();
builder.Services.AddScoped<ILiveTrackingUpdatePublisher, SignalRLiveTrackingUpdatePublisher>();
builder.Services.AddScoped<IGeofenceEventPublisher, SignalRGeofenceEventPublisher>();
builder.Services.Configure<DevelopmentBootstrapOptions>(
    builder.Configuration.GetSection(DevelopmentBootstrapOptions.SectionName));
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(
            Path.Combine(builder.Environment.ContentRootPath, ".artifacts", "data-protection-keys")));

    builder.Services.AddScoped<IDevelopmentBootstrapService, DevelopmentBootstrapService>();
}
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
if (builder.Environment.IsDevelopment())
{
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/dev/sign-in";
        options.LogoutPath = "/dev/sign-out";
        options.Events.OnValidatePrincipal = _ => Task.CompletedTask;
    });
}
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSignalR();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseWhen(
    context => context.Request.Path != TelemetryIngestionDefaults.HttpTelemetryRoute,
    branch => branch.UseStatusCodePagesWithReExecute(
        "/not-found",
        createScopeForStatusCodePages: true));
app.UseHttpsRedirection();

app.UseAuthentication();
app.Use(async (context, next) =>
{
    var identityAuthentication = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
    if (identityAuthentication.Succeeded
        && identityAuthentication.Principal?.Identity?.IsAuthenticated == true)
    {
        var userIdValue = identityAuthentication.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(userIdValue, out var userId))
        {
            var dbContext = context.RequestServices.GetRequiredService<FleetyDbContext>();
            var isActive = await dbContext.Users.AnyAsync(user => user.Id == userId && user.IsActive);
            if (!isActive)
            {
                await context.SignOutAsync(IdentityConstants.ApplicationScheme);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }
    }

    await next();
});
app.UseAuthorization();

app.UseAntiforgery();

app.MapOperationalHealthEndpoint();
app.MapOperationalTelemetryMetricsEndpoint();
app.MapMeEndpoint();
app.MapVehicleGroupsEndpoint();
app.MapVehiclesEndpoint();
app.MapDriversEndpoint();
app.MapTrackingDevicesEndpoint();
app.MapDriverAssignmentsEndpoint();
app.MapDeviceAssignmentsEndpoint();
app.MapLiveTrackingEndpoint();
app.MapTripsEndpoint();
app.MapReportsEndpoint();
app.MapDashboardEndpoint();
app.MapMaintenancePlansEndpoint();
app.MapMaintenanceRecordsEndpoint();
app.MapGeofencesEndpoint();
app.MapGeofenceEventsEndpoint();
app.MapAlertRulesEndpoint();
app.MapAlertsEndpoint();
app.MapAlertNotificationsEndpoint();
app.MapOrganizationUsersEndpoint();
app.MapOrganizationEndpoint();
app.MapHttpTelemetryIngestionEndpoint();
app.MapHub<LiveTrackingHub>("/hubs/live-tracking");
if (app.Environment.IsDevelopment())
{
    app.MapDevelopmentEndpoints();
}

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program
{
}
