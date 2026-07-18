using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Fleety.Application.Alerts;
using Fleety.Application.Authorization;
using Fleety.Application.Dashboard;
using Fleety.Application.Fleet;
using Fleety.Application.Geofences;
using Fleety.Application.Identity;
using Fleety.Application.LiveTracking;
using Fleety.Application.Maintenance;
using Fleety.Application.Reports;
using Fleety.Application.Trips;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Maintenance;
using Fleety.Domain.Telemetry;
using Fleety.Domain.Trips;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fleety.E2E.Tests.Ui;

public sealed class RegistryPagesTests
{
    public static TheoryData<string, string> Routes => new()
    {
        { "/dashboard", "Dashboard" },
        { "/live", "Live Tracking" },
        { "/trips", "Trips" },
        { "/reports", "Reports" },
        { "/maintenance", "Maintenance" },
        { "/alerts", "Alerts" },
        { "/alert-rules", "Alert Rules" },
        { "/geofences", "Geofences" },
        { "/geofence-events", "Geofence Events" },
        { "/vehicles", "Vehicles" },
        { "/drivers", "Drivers" },
        { "/devices", "Tracking Devices" },
        { "/assignments", "Assignments" }
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task RegistryPage_RejectsAnonymousUser(string route, string _)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync(route);

        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task RegistryPage_RendersForAuthenticatedUser(string route, string expectedHeading)
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-100");
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var device = new TrackingDevice(TrackingDeviceId.New(), organizationId, "device-100", "http-json", "hash");
        var liveTracking = CreateLiveTrackingRepository(organizationId.Value, vehicleGroup.Id.Value, vehicle.Id.Value, driver.Id.Value, device.Id.Value);
        var tripHistory = CreateTripHistoryRepository(organizationId.Value, vehicleGroup.Id.Value, vehicle.Id.Value, driver.Id.Value);
        var vehicleActivity = CreateVehicleActivityReportRepository(vehicleGroup.Id.Value, vehicle.Id.Value, driver.Id.Value);
        var geofence = CreateGeofence(organizationId, vehicleGroup.Id);
        var geofenceEvents = CreateGeofenceEventHistoryRepository(
            organizationId.Value,
            vehicleGroup.Id.Value,
            vehicle.Id.Value,
            geofence.Id.Value);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            liveTracking,
            tripHistory,
            vehicleActivity,
            new InMemoryGeofenceRepository([geofence]),
            geofenceEvents);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync(route);

        Assert.Contains(expectedHeading, html);
    }

    [Fact]
    public async Task LiveTrackingPage_RendersCoreRegionsForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-100");
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var device = new TrackingDevice(TrackingDeviceId.New(), organizationId, "device-100", "http-json", "hash");
        var liveTracking = CreateLiveTrackingRepository(organizationId.Value, vehicleGroup.Id.Value, vehicle.Id.Value, driver.Id.Value, device.Id.Value);
        var geofence = CreateGeofence(organizationId, vehicleGroup.Id);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            liveTracking,
            geofenceRepository: new InMemoryGeofenceRepository([geofence]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/live");

        Assert.Contains("Live Tracking", html);
        Assert.Contains("Fleet status summary", html);
        Assert.Contains("Live map area", html);
        Assert.Contains("data-testid=\"live-map\"", html);
        Assert.Contains("data-testid=\"live-geofences-toggle\"", html);
        Assert.Contains("data-testid=\"live-connection-status\"", html);
        Assert.Contains("data-testid=\"live-geofence-events\"", html);
        Assert.Contains("Recent geofence events", html);
        Assert.Contains("No geofence events received in this session.", html);
        Assert.Contains("Vehicle Detail", html);
        Assert.Contains("Maintenance", html);
        Assert.Contains("Unavailable since", html);
    }

    [Fact]
    public async Task TripsPage_RendersRouteMapForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-100");
        var driver = new Driver(DriverId.New(), organizationId, "Jane Driver");
        var device = new TrackingDevice(TrackingDeviceId.New(), organizationId, "device-100", "http-json", "hash");
        var tripHistory = CreateTripHistoryRepository(organizationId.Value, vehicleGroup.Id.Value, vehicle.Id.Value, driver.Id.Value);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository([driver]),
            new InMemoryTrackingDeviceRepository([device]),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            tripHistory: tripHistory);
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/trips");

        Assert.Contains("Trip detail", html);
        Assert.Contains("Route points", html);
        Assert.Contains("data-testid=\"trip-route-map\"", html);
        Assert.Contains("Trip route map area", html);
        Assert.Contains("data-testid=\"trips-export-csv\"", html);
        Assert.Contains("/api/trips/export.csv?limit=100", html);
        Assert.DoesNotContain("data-testid=\"vehicle-activity-export-csv\"", html);
    }

    [Fact]
    public async Task ReportsPage_RendersVehicleActivityExportForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicleId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            vehicleActivity: CreateVehicleActivityReportRepository(vehicleGroup.Id.Value, vehicleId, driverId));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/reports");

        Assert.Contains("Reports", html);
        Assert.Contains("Vehicle activity", html);
        Assert.Contains("href=\"/reports\"", html);
        Assert.Contains("data-testid=\"reports-vehicle-group-filter\"", html);
        Assert.Contains("data-testid=\"reports-from-filter\"", html);
        Assert.Contains("data-testid=\"reports-to-filter\"", html);
        Assert.Contains("data-testid=\"vehicle-activity-summary\"", html);
        Assert.Contains("data-testid=\"report-summary-vehicles\">2</strong>", html);
        Assert.Contains("data-testid=\"report-summary-active-trips\">3</strong>", html);
        Assert.Contains("data-testid=\"report-summary-completed-trips\">7</strong>", html);
        Assert.Contains("data-testid=\"report-summary-distance\">5.4 km</strong>", html);
        Assert.Contains("data-testid=\"report-summary-duration\">1h 25m</strong>", html);
        Assert.Contains("data-testid=\"vehicle-activity-preview-table\"", html);
        Assert.Contains("FLT-REPORT", html);
        Assert.Contains("FLT-SECOND", html);
        Assert.Contains("Report Driver", html);
        Assert.Contains("3 (2 done, 1 active)", html);
        Assert.Contains("4.2 km", html);
        Assert.Contains("1h 5m", html);
        Assert.Contains(">7<", html);
        Assert.Contains(">Apply</button>", html);
        Assert.Contains(">Reset</button>", html);
        Assert.Contains("data-testid=\"reports-vehicle-activity-export-csv\"", html);
        Assert.Contains("/api/reports/vehicle-activity.csv?limit=500", html);
        Assert.Contains("data-testid=\"reports-idle-vehicles-export-csv\"", html);
        Assert.Contains("/api/reports/idle-vehicles.csv?limit=500", html);
        Assert.Contains("data-testid=\"reports-offline-vehicles-export-csv\"", html);
        Assert.Contains("/api/reports/offline-vehicles.csv?limit=500", html);
        Assert.Contains("data-testid=\"reports-driver-activity-export-csv\"", html);
        Assert.Contains("/api/reports/driver-activity.csv?limit=500", html);
        Assert.Contains("data-testid=\"reports-maintenance-export-csv\"", html);
        Assert.Contains("/api/reports/maintenance.csv?limit=500", html);
    }

    [Fact]
    public async Task DashboardPage_RendersSummaryAndDrillThroughForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            dashboardSummary: new InMemoryDashboardSummaryRepository(vehicleGroup.Id.Value));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/dashboard");

        Assert.Contains("Dashboard", html);
        Assert.Contains("href=\"/dashboard\"", html);
        Assert.Contains("data-testid=\"dashboard-vehicle-group-filter\"", html);
        Assert.Contains("data-testid=\"dashboard-from-filter\"", html);
        Assert.Contains("data-testid=\"dashboard-to-filter\"", html);
        Assert.Contains("data-testid=\"dashboard-period\"", html);
        Assert.Contains("data-testid=\"dashboard-metrics\"", html);
        Assert.Contains("data-testid=\"dashboard-metric\"", html);
        Assert.Contains("Vehicles", html);
        Assert.Contains(">12<", html);
        Assert.Contains("Open alerts", html);
        Assert.Contains(">5<", html);
        Assert.Contains("1.2 km", html);
        Assert.Contains("15m 0s", html);
        Assert.Contains("87.5%", html);
        Assert.Contains("data-testid=\"dashboard-fleet-status\"", html);
        Assert.Contains("Moving", html);
        Assert.Contains("href=\"/live?status=Moving\"", html);
        Assert.Contains("data-testid=\"dashboard-trip-summary\"", html);
        Assert.Contains("href=\"/trips?vehicleGroupId=", html);
        Assert.Contains("data-testid=\"dashboard-alert-summary\"", html);
        Assert.Contains("href=\"/alerts?status=open", html);
        Assert.Contains("data-testid=\"dashboard-maintenance-summary\"", html);
        Assert.Contains("href=\"/maintenance\"", html);
        Assert.Contains(">Apply</button>", html);
        Assert.Contains(">Reset</button>", html);
    }

    [Fact]
    public async Task MaintenancePage_RendersPlansRecordsAndActionsForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-MNT");
        var plan = new MaintenancePlan(
            MaintenancePlanId.New(),
            organizationId,
            "Oil service",
            "Engine oil and filters",
            180,
            10_000,
            250,
            [vehicleGroup.Id]);
        plan.AdvanceAfterCompletion(
            DateTimeOffset.Parse("2026-07-18T09:00:00Z", CultureInfo.InvariantCulture),
            125_000,
            450);
        var record = new MaintenanceRecord(
            MaintenanceRecordId.New(),
            organizationId,
            plan.Id,
            vehicle.Id,
            vehicleGroup.Id,
            DateTimeOffset.Parse("2026-07-19T08:00:00Z", CultureInfo.InvariantCulture),
            "Shop appointment");
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            maintenancePlans: new InMemoryMaintenancePlanRepository([plan]),
            maintenanceRecords: new InMemoryMaintenanceRecordRepository([record]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/maintenance");

        Assert.Contains("Maintenance", html);
        Assert.Contains("href=\"/maintenance\"", html);
        Assert.Contains("data-testid=\"maintenance-summary\"", html);
        Assert.Contains("data-testid=\"maintenance-group-filter\"", html);
        Assert.Contains("data-testid=\"maintenance-status-filter\"", html);
        Assert.Contains("data-testid=\"maintenance-plan-name-input\"", html);
        Assert.Contains("data-testid=\"maintenance-plan-group-assignments\"", html);
        Assert.Contains("data-testid=\"maintenance-record-plan-input\"", html);
        Assert.Contains("data-testid=\"maintenance-record-vehicle-input\"", html);
        Assert.Contains("data-testid=\"maintenance-plans-list\"", html);
        Assert.Contains("data-testid=\"maintenance-plan-row\"", html);
        Assert.Contains("Oil service", html);
        Assert.Contains("180 days, 10000 m, 250 engine hours", html);
        Assert.Contains("Next due:", html);
        Assert.Contains("Groups: Primary", html);
        Assert.Contains("data-testid=\"maintenance-records-list\"", html);
        Assert.Contains("data-testid=\"maintenance-record-row\"", html);
        Assert.Contains("FLT-MNT", html);
        Assert.Contains("Shop appointment", html);
        Assert.Contains(">Complete</button>", html);
        Assert.Contains(">Cancel</button>", html);
        Assert.Contains(">Deactivate</button>", html);
    }

    [Fact]
    public async Task GeofenceEventsPage_RendersHistoryForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "North Region");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-GEO");
        var geofence = CreateGeofence(organizationId, vehicleGroup.Id);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            geofenceRepository: new InMemoryGeofenceRepository([geofence]),
            geofenceEventHistory: CreateGeofenceEventHistoryRepository(
                organizationId.Value,
                vehicleGroup.Id.Value,
                vehicle.Id.Value,
                geofence.Id.Value));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/geofence-events");

        Assert.Contains("Geofence Events", html);
        Assert.Contains("href=\"/geofence-events\"", html);
        Assert.Contains("data-testid=\"geofence-events-vehicle-group-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-vehicle-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-geofence-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-type-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-from-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-to-filter\"", html);
        Assert.Contains("data-testid=\"geofence-events-export-csv\"", html);
        Assert.Contains("/api/geofence-events/export.csv?limit=500", html);
        Assert.Contains("data-testid=\"geofence-events-table\"", html);
        Assert.Contains("FLT-GEO", html);
        Assert.Contains("North Region", html);
        Assert.Contains("Depot Yard", html);
        Assert.Contains("Depot", html);
        Assert.Contains(">Entered</td>", html);
        Assert.Contains(">Exited</td>", html);
        Assert.Contains("35.721900, 51.334700", html);
        Assert.Contains(">Apply</button>", html);
        Assert.Contains(">Reset</button>", html);
    }

    [Fact]
    public async Task GeofencesPage_RendersManagementForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var primaryGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "North Region");
        var secondaryGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Depot Fleet");
        var activeGeofence = new Geofence(
            GeofenceId.New(),
            organizationId,
            "Depot Yard",
            "Depot",
            35.7219,
            51.3347,
            250,
            [primaryGroup.Id, secondaryGroup.Id]);
        var polygonGeofence = Geofence.CreatePolygon(
            GeofenceId.New(),
            organizationId,
            "Warehouse Polygon",
            "Warehouse",
            [
                new GeofencePolygonCoordinate(35.7419, 51.3547),
                new GeofencePolygonCoordinate(35.7419, 51.3647),
                new GeofencePolygonCoordinate(35.7519, 51.3647),
                new GeofencePolygonCoordinate(35.7519, 51.3547)
            ],
            [primaryGroup.Id]);
        var inactiveGeofence = new Geofence(
            GeofenceId.New(),
            organizationId,
            "Customer Zone",
            "Customer",
            35.7319,
            51.3447,
            500,
            [secondaryGroup.Id]);
        inactiveGeofence.ChangeStatus(GeofenceStatuses.Inactive);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([primaryGroup, secondaryGroup]),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            geofenceRepository: new InMemoryGeofenceRepository([activeGeofence, polygonGeofence, inactiveGeofence]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/geofences");

        Assert.Contains("Geofences", html);
        Assert.Contains("href=\"/geofences\"", html);
        Assert.Contains("Create Geofence", html);
        Assert.Contains("data-testid=\"geofences-name-input\"", html);
        Assert.Contains("data-testid=\"geofences-category-input\"", html);
        Assert.Contains("data-testid=\"geofences-shape-selector\"", html);
        Assert.Contains("data-testid=\"geofences-latitude-input\"", html);
        Assert.Contains("data-testid=\"geofences-longitude-input\"", html);
        Assert.Contains("data-testid=\"geofences-radius-input\"", html);
        Assert.Contains("data-testid=\"geofence-editor-map\"", html);
        Assert.Contains("Geofence editor map area", html);
        Assert.Contains("data-testid=\"geofences-group-assignments\"", html);
        Assert.Contains("data-testid=\"geofences-group-checkbox\"", html);
        Assert.Contains("data-testid=\"geofences-list\"", html);
        Assert.Contains("data-testid=\"geofences-row\"", html);
        Assert.Contains("Depot Yard", html);
        Assert.Contains("Warehouse Polygon", html);
        Assert.Contains("Customer Zone", html);
        Assert.Contains("Depot - 35.721900, 51.334700 - 250 m", html);
        Assert.Contains("Warehouse - Polygon - 4 vertices", html);
        Assert.Contains("Groups: North Region, Depot Fleet", html);
        Assert.Contains("Active", html);
        Assert.Contains("Inactive", html);
        Assert.Contains(">Edit</button>", html);
        Assert.Contains(">Deactivate</button>", html);
        Assert.Contains(">Activate</button>", html);
    }

    [Fact]
    public async Task AlertRulesPage_RendersManagementForAuthenticatedUser()
    {
        var organizationId = OrganizationId.New();
        var primaryGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "North Region");
        var secondaryGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Depot Fleet");
        var geofenceRule = new AlertRule(
            AlertRuleId.New(),
            organizationId,
            "Depot crossings",
            AlertRuleTypes.GeofenceEvent,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            [primaryGroup.Id, secondaryGroup.Id]);
        var overspeedRule = new AlertRule(
            AlertRuleId.New(),
            organizationId,
            "High speed",
            AlertRuleTypes.Overspeed,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            600,
            [primaryGroup.Id],
            95);
        overspeedRule.ChangeStatus(AlertRuleStatuses.Inactive);
        var idleRule = new AlertRule(
            AlertRuleId.New(),
            organizationId,
            "Long idle",
            AlertRuleTypes.Idle,
            AlertSeverities.Medium,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            [secondaryGroup.Id],
            idleThresholdSeconds: 900);
        var offlineRule = new AlertRule(
            AlertRuleId.New(),
            organizationId,
            "Vehicle offline",
            AlertRuleTypes.Offline,
            AlertSeverities.High,
            AlertRuleGeofenceEventModes.EnteredOrExited,
            300,
            [primaryGroup.Id],
            offlineThresholdSeconds: 1800);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([primaryGroup, secondaryGroup]),
            new InMemoryVehicleRepository(),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            alertRules: new InMemoryAlertRuleRepository([geofenceRule, overspeedRule, idleRule, offlineRule]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/alert-rules");

        Assert.Contains("Alert Rules", html);
        Assert.Contains("href=\"/alert-rules\"", html);
        Assert.Contains("Create Alert Rule", html);
        Assert.Contains("data-testid=\"alert-rules-name-input\"", html);
        Assert.Contains("data-testid=\"alert-rules-type-selector\"", html);
        Assert.Contains("data-testid=\"alert-rules-severity-input\"", html);
        Assert.Contains("data-testid=\"alert-rules-suppression-input\"", html);
        Assert.Contains("data-testid=\"alert-rules-geofence-mode-input\"", html);
        Assert.Contains("data-testid=\"alert-rules-group-assignments\"", html);
        Assert.Contains("data-testid=\"alert-rules-group-checkbox\"", html);
        Assert.Contains("data-testid=\"alert-rules-list\"", html);
        Assert.Contains("data-testid=\"alert-rules-row\"", html);
        Assert.Contains("Depot crossings", html);
        Assert.Contains("High speed", html);
        Assert.Contains("Long idle", html);
        Assert.Contains("Vehicle offline", html);
        Assert.Contains("Geofence entered or exited - Medium - suppress 300s", html);
        Assert.Contains("Overspeed above 95 kph - High - suppress 600s", html);
        Assert.Contains("Idle for 15m - Medium - suppress 300s", html);
        Assert.Contains("Offline for 30m - High - suppress 300s", html);
        Assert.Contains("Groups: North Region, Depot Fleet", html);
        Assert.Contains("Active", html);
        Assert.Contains("Inactive", html);
        Assert.Contains(">Edit</button>", html);
        Assert.Contains(">Deactivate</button>", html);
        Assert.Contains(">Activate</button>", html);
        Assert.Contains(">Archive</button>", html);
    }

    [Fact]
    public async Task AlertsPage_RendersAssignmentAndNoteControls()
    {
        var organizationId = OrganizationId.New();
        var dispatcherId = Guid.NewGuid();
        var vehicleGroup = new VehicleGroup(VehicleGroupId.New(), organizationId, "Primary");
        var vehicle = new Vehicle(VehicleId.New(), organizationId, vehicleGroup.Id, "FLT-100");
        var notification = new AlertNotification(
            AlertNotificationId.New(),
            organizationId,
            AlertId.New(),
            recipientUserId: null,
            "Alert notification",
            "High alert from TelemetryOverspeed",
            DateTimeOffset.UtcNow);
        var alert = new Alert(
            AlertId.New(),
            organizationId,
            vehicle.Id,
            vehicleGroup.Id,
            AlertSourceTypes.GeofenceEvent,
            Guid.NewGuid(),
            geofenceId: null,
            sourceTelemetryRecordId: null,
            "FLT-100 entered Depot",
            AlertSeverities.Medium,
            DateTimeOffset.UtcNow,
            35.6892,
            51.3890,
            DateTimeOffset.UtcNow);
        alert.AddNote(AlertNoteId.New(), UserId.New(), "Driver contacted", DateTimeOffset.UtcNow);
        await using var app = CreateAuthenticatedApp(
            new InMemoryVehicleGroupRepository([vehicleGroup]),
            new InMemoryVehicleRepository([vehicle]),
            new InMemoryDriverRepository(),
            new InMemoryTrackingDeviceRepository(),
            new InMemoryDriverAssignmentRepository(),
            new InMemoryDeviceAssignmentRepository(),
            alertRepository: new InMemoryAlertRepository([alert]),
            alertAssignees: new InMemoryAlertAssigneeRepository(
                [new AlertAssigneeDto(dispatcherId, "Dispatcher Jane", "dispatcher@example.test")]),
            alertNotifications: new InMemoryAlertNotificationRepository([notification]));
        using var client = app.CreateClient();
        AddAuthHeaders(client, organizationId.Value);

        var html = await client.GetStringAsync("/alerts");

        Assert.Contains("Assigned", html);
        Assert.Contains("Escalation", html);
        Assert.Contains("Not escalated", html);
        Assert.Contains("Notes", html);
        Assert.Contains("Driver contacted", html);
        Assert.Contains("Notifications", html);
        Assert.Contains("data-testid=\"alert-notifications-table\"", html);
        Assert.Contains("Alert notification", html);
        Assert.Contains("data-testid=\"alert-notification-read\"", html);
        Assert.Contains("data-testid=\"alerts-assign\"", html);
        Assert.Contains("data-testid=\"alerts-assignee-select\"", html);
        Assert.Contains("data-testid=\"alerts-assign-user\"", html);
        Assert.Contains("Dispatcher Jane", html);
        Assert.Contains("data-testid=\"alerts-escalate\"", html);
        Assert.Contains("data-testid=\"alerts-note-input\"", html);
        Assert.Contains("data-testid=\"alerts-add-note\"", html);
    }

    private static WebApplicationFactory<Program> CreateAuthenticatedApp(
        InMemoryVehicleGroupRepository vehicleGroups,
        InMemoryVehicleRepository vehicles,
        InMemoryDriverRepository drivers,
        InMemoryTrackingDeviceRepository devices,
        InMemoryDriverAssignmentRepository driverAssignments,
        InMemoryDeviceAssignmentRepository deviceAssignments,
        ILiveTrackingRepository? liveTracking = null,
        ITripHistoryRepository? tripHistory = null,
        IVehicleActivityReportRepository? vehicleActivity = null,
        IGeofenceRepository? geofenceRepository = null,
        IGeofenceEventHistoryRepository? geofenceEventHistory = null,
        IAlertRuleRepository? alertRules = null,
        InMemoryAlertRepository? alertRepository = null,
        IAlertAssigneeRepository? alertAssignees = null,
        IAlertNotificationRepository? alertNotifications = null,
        IDashboardSummaryRepository? dashboardSummary = null,
        IMaintenancePlanRepository? maintenancePlans = null,
        IMaintenanceRecordRepository? maintenanceRecords = null)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                        options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.AuthenticationScheme,
                        _ => { });

                    services.RemoveAll<IVehicleGroupRepository>();
                    services.RemoveAll<IVehicleRepository>();
                    services.RemoveAll<IDriverRepository>();
                    services.RemoveAll<ITrackingDeviceRepository>();
                    services.RemoveAll<ITrackingDeviceSecretService>();
                    services.RemoveAll<IDriverAssignmentRepository>();
                    services.RemoveAll<IDeviceAssignmentRepository>();
                    services.RemoveAll<ILiveTrackingRepository>();
                    services.RemoveAll<ITripHistoryRepository>();
                    services.RemoveAll<IVehicleActivityReportRepository>();
                    services.RemoveAll<IGeofenceRepository>();
                    services.RemoveAll<IGeofenceEventHistoryRepository>();
                    services.RemoveAll<IAlertRuleRepository>();
                    services.RemoveAll<IAlertRepository>();
                    services.RemoveAll<IAlertReadRepository>();
                    services.RemoveAll<IAlertAssigneeRepository>();
                    services.RemoveAll<IAlertNotificationRepository>();
                    services.RemoveAll<IDashboardSummaryRepository>();
                    services.RemoveAll<IMaintenancePlanRepository>();
                    services.RemoveAll<IMaintenanceRecordRepository>();
                    services.RemoveAll<IOrganizationSettingsRepository>();
                    services.AddSingleton<IVehicleGroupRepository>(vehicleGroups);
                    services.AddSingleton<IVehicleRepository>(vehicles);
                    services.AddSingleton<IDriverRepository>(drivers);
                    services.AddSingleton<ITrackingDeviceRepository>(devices);
                    services.AddSingleton<ITrackingDeviceSecretService>(new FakeSecretService());
                    services.AddSingleton<IDriverAssignmentRepository>(driverAssignments);
                    services.AddSingleton<IDeviceAssignmentRepository>(deviceAssignments);
                    services.AddSingleton(liveTracking ?? new InMemoryLiveTrackingRepository());
                    services.AddSingleton(tripHistory ?? new InMemoryTripHistoryRepository());
                    services.AddSingleton(vehicleActivity ?? new InMemoryVehicleActivityReportRepository());
                    services.AddSingleton(geofenceRepository ?? new InMemoryGeofenceRepository());
                    services.AddSingleton(geofenceEventHistory ?? new InMemoryGeofenceEventHistoryRepository());
                    services.AddSingleton(alertRules ?? new InMemoryAlertRuleRepository());
                    var alerts = alertRepository ?? new InMemoryAlertRepository();
                    services.AddSingleton<IAlertRepository>(alerts);
                    services.AddSingleton<IAlertReadRepository>(new InMemoryAlertReadRepository(alerts.Alerts));
                    services.AddSingleton(alertAssignees ?? new InMemoryAlertAssigneeRepository());
                    services.AddSingleton(alertNotifications ?? new InMemoryAlertNotificationRepository());
                    services.AddSingleton(dashboardSummary ?? new InMemoryDashboardSummaryRepository());
                    services.AddSingleton(maintenancePlans ?? new InMemoryMaintenancePlanRepository());
                    services.AddSingleton(maintenanceRecords ?? new InMemoryMaintenanceRecordRepository());
                    services.AddSingleton<IOrganizationSettingsRepository>(
                        new InMemoryOrganizationSettingsRepository(TimeZoneInfo.Utc.Id));
                });
            });
    }

    private static InMemoryLiveTrackingRepository CreateLiveTrackingRepository(
        Guid organizationId,
        Guid vehicleGroupId,
        Guid vehicleId,
        Guid driverId,
        Guid deviceId)
    {
        var now = DateTimeOffset.UtcNow;
        return new InMemoryLiveTrackingRepository(
            [
                new LiveVehicleReadModel(
                    vehicleId,
                    organizationId,
                    vehicleGroupId,
                    "FLT-100",
                    null,
                    "Ford",
                    "Transit",
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    LatestVehicleStateStatuses.Moving,
                    35.7219,
                    51.3347,
                    42.5,
                    90,
                    true,
                    now,
                    now,
                    now,
                    false,
                    driverId,
                    "Jane Driver",
                    deviceId,
                    "device-100",
                    "http-json",
                    true,
                    now.AddHours(-1)),
                new LiveVehicleReadModel(
                    Guid.NewGuid(),
                    organizationId,
                    vehicleGroupId,
                    "FLT-200",
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    false,
                    null,
                    null,
                    null,
                    null,
                    null)
            ],
            [
                new LiveVehicleTrailPointDto(
                    Guid.NewGuid(),
                    now,
                    now,
                    35.7219,
                    51.3347,
                    42.5,
                    90,
                    true)
            ]);
    }

    private static InMemoryTripHistoryRepository CreateTripHistoryRepository(
        Guid organizationId,
        Guid vehicleGroupId,
        Guid vehicleId,
        Guid driverId)
    {
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-45);
        var endedAt = startedAt.AddMinutes(30);
        var tripId = Guid.NewGuid();

        return new InMemoryTripHistoryRepository(
            [
                new TripHistoryReadModel(
                    tripId,
                    organizationId,
                    vehicleId,
                    vehicleGroupId,
                    "FLT-100",
                    driverId,
                    "Jane Driver",
                    TripStatuses.Completed,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    startedAt,
                    endedAt,
                    endedAt,
                    3400,
                    2)
            ],
            [
                new TripRoutePointDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    startedAt,
                    35.7219,
                    51.3347,
                    42.5,
                    90,
                    1),
                new TripRoutePointDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    endedAt,
                    35.7319,
                    51.3447,
                    30,
                    80,
                    2)
            ]);
    }

    private static InMemoryVehicleActivityReportRepository CreateVehicleActivityReportRepository(
        Guid vehicleGroupId,
        Guid vehicleId,
        Guid driverId)
    {
        return new InMemoryVehicleActivityReportRepository(
        [
            new VehicleActivityReportRow(
                vehicleId,
                vehicleGroupId,
                "FLT-REPORT",
                driverId,
                "Report Driver",
                LatestVehicleStateStatuses.Moving,
                DateTimeOffset.UtcNow.AddMinutes(-5),
                DateTimeOffset.UtcNow.AddMinutes(-4),
                3,
                2,
                1,
                4200,
                3900,
                7),
            new VehicleActivityReportRow(
                Guid.NewGuid(),
                vehicleGroupId,
                "FLT-SECOND",
                null,
                null,
                LatestVehicleStateStatuses.Stopped,
                null,
                null,
                5,
                5,
                2,
                1200,
                1200,
                7)
        ]);
    }

    private static Geofence CreateGeofence(OrganizationId organizationId, VehicleGroupId vehicleGroupId)
    {
        return new Geofence(
            GeofenceId.New(),
            organizationId,
            "Depot Yard",
            "Depot",
            35.7219,
            51.3347,
            250,
            [vehicleGroupId]);
    }

    private static InMemoryGeofenceEventHistoryRepository CreateGeofenceEventHistoryRepository(
        Guid organizationId,
        Guid vehicleGroupId,
        Guid vehicleId,
        Guid geofenceId)
    {
        var now = DateTimeOffset.UtcNow;
        return new InMemoryGeofenceEventHistoryRepository(
        [
            new GeofenceEventHistoryReadModel(
                Guid.NewGuid(),
                organizationId,
                vehicleId,
                vehicleGroupId,
                "FLT-GEO",
                geofenceId,
                "Depot Yard",
                "Depot",
                GeofenceEventTypes.Entered,
                now.AddMinutes(-10),
                Guid.NewGuid(),
                35.7219,
                51.3347),
            new GeofenceEventHistoryReadModel(
                Guid.NewGuid(),
                organizationId,
                vehicleId,
                vehicleGroupId,
                "FLT-GEO",
                geofenceId,
                "Depot Yard",
                "Depot",
                GeofenceEventTypes.Exited,
                now.AddMinutes(-5),
                Guid.NewGuid(),
                35.7319,
                51.3447)
        ]);
    }

    private static void AddAuthHeaders(HttpClient client, Guid organizationId)
    {
        client.DefaultRequestHeaders.Add("X-Test-OrganizationId", organizationId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string AuthenticationScheme = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-OrganizationId", out var organizationId)
                || !Request.Headers.TryGetValue("X-Test-UserId", out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
            [
                new Claim(FleetyClaimTypes.OrganizationId, organizationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, FleetyRoles.OrganizationAdministrator)
            ], AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class FakeSecretService : ITrackingDeviceSecretService
    {
        public string GenerateSecret() => "plain-secret";

        public string HashSecret(string plaintextSecret) => $"hash:{plaintextSecret}";

        public bool VerifySecret(string plaintextSecret, string secretHash) =>
            secretHash == HashSecret(plaintextSecret);
    }

    private sealed class InMemoryVehicleGroupRepository(IEnumerable<VehicleGroup>? groups = null)
        : IVehicleGroupRepository
    {
        private readonly List<VehicleGroup> groups = groups?.ToList() ?? [];

        public Task AddAsync(VehicleGroup vehicleGroup, CancellationToken cancellationToken)
        {
            groups.Add(vehicleGroup);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByNameAsync(
            OrganizationId organizationId,
            string name,
            VehicleGroupId? excludedVehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(groups.Any(group =>
                group.OrganizationId == organizationId
                && group.Id != excludedVehicleGroupId
                && string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase)));

        public Task<VehicleGroup?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult(groups.SingleOrDefault(group =>
                group.OrganizationId == organizationId
                && group.Id == vehicleGroupId));

        public Task<IReadOnlyCollection<VehicleGroup>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<VehicleGroup>>(
                groups.Where(group => group.OrganizationId == organizationId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryVehicleRepository(IEnumerable<Vehicle>? vehicles = null) : IVehicleRepository
    {
        private readonly List<Vehicle> vehicles = vehicles?.ToList() ?? [];

        public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            vehicles.Add(vehicle);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActivePlateAsync(
            OrganizationId organizationId,
            string plateNumber,
            VehicleId? excludedVehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.Any(vehicle =>
                vehicle.OrganizationId == organizationId
                && !vehicle.IsArchived
                && vehicle.Id != excludedVehicleId
                && string.Equals(vehicle.PlateNumber, plateNumber, StringComparison.OrdinalIgnoreCase)));

        public Task<Vehicle?> GetByIdAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Id == vehicleId));

        public Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Vehicle>>(
                vehicles.Where(vehicle => vehicle.OrganizationId == organizationId && !vehicle.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverRepository(IEnumerable<Driver>? drivers = null) : IDriverRepository
    {
        private readonly List<Driver> drivers = drivers?.ToList() ?? [];

        public Task AddAsync(Driver driver, CancellationToken cancellationToken)
        {
            drivers.Add(driver);
            return Task.CompletedTask;
        }

        public Task<Driver?> GetByIdAsync(
            OrganizationId organizationId,
            DriverId driverId,
            CancellationToken cancellationToken) =>
            Task.FromResult(drivers.SingleOrDefault(driver =>
                driver.OrganizationId == organizationId
                && driver.Id == driverId));

        public Task<IReadOnlyCollection<Driver>> ListActiveByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Driver>>(
                drivers.Where(driver => driver.OrganizationId == organizationId && !driver.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryTrackingDeviceRepository(IEnumerable<TrackingDevice>? devices = null)
        : ITrackingDeviceRepository
    {
        private readonly List<TrackingDevice> devices = devices?.ToList() ?? [];

        public Task AddAsync(TrackingDevice device, CancellationToken cancellationToken)
        {
            devices.Add(device);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsActiveExternalDeviceIdAsync(
            OrganizationId organizationId,
            string externalDeviceId,
            TrackingDeviceId? excludedDeviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(devices.Any(device =>
                device.OrganizationId == organizationId
                && device.Status == TrackingDeviceStatuses.Active
                && device.Id != excludedDeviceId
                && string.Equals(device.ExternalDeviceId, externalDeviceId, StringComparison.OrdinalIgnoreCase)));

        public Task<TrackingDevice?> GetByIdAsync(
            OrganizationId organizationId,
            TrackingDeviceId deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(devices.SingleOrDefault(device =>
                device.OrganizationId == organizationId
                && device.Id == deviceId));

        public Task<IReadOnlyCollection<TrackingDevice>> ListByExternalDeviceIdAsync(
            string externalDeviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                devices.Where(device => string.Equals(
                    device.ExternalDeviceId,
                    externalDeviceId,
                    StringComparison.OrdinalIgnoreCase)).ToArray());

        public Task<IReadOnlyCollection<TrackingDevice>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<TrackingDevice>>(
                devices.Where(device => device.OrganizationId == organizationId && !device.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDriverAssignmentRepository(IEnumerable<DriverAssignment>? assignments = null)
        : IDriverAssignmentRepository
    {
        private readonly List<DriverAssignment> assignments = assignments?.ToList() ?? [];

        public Task AddAsync(DriverAssignment assignment, CancellationToken cancellationToken)
        {
            assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DriverAssignment?> GetByIdAsync(
            OrganizationId organizationId,
            DriverAssignmentId assignmentId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.Id == assignmentId));

        public Task<DriverAssignment?> GetActiveByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.VehicleId == vehicleId
                && assignment.IsActive));

        public Task<DriverAssignment?> GetActiveByDriverAsync(
            OrganizationId organizationId,
            DriverId driverId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.DriverId == driverId
                && assignment.IsActive));

        public Task<IReadOnlyCollection<DriverAssignment>> ListByDriverAsync(
            OrganizationId organizationId,
            DriverId driverId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DriverAssignment>>(
                assignments.Where(assignment =>
                    assignment.OrganizationId == organizationId
                    && assignment.DriverId == driverId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryDeviceAssignmentRepository(IEnumerable<DeviceAssignment>? assignments = null)
        : IDeviceAssignmentRepository
    {
        private readonly List<DeviceAssignment> assignments = assignments?.ToList() ?? [];

        public Task AddAsync(DeviceAssignment assignment, CancellationToken cancellationToken)
        {
            assignments.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<DeviceAssignment?> GetByIdAsync(
            OrganizationId organizationId,
            DeviceAssignmentId assignmentId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.Id == assignmentId));

        public Task<DeviceAssignment?> GetActiveByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.VehicleId == vehicleId
                && assignment.IsActive));

        public Task<DeviceAssignment?> GetActiveByDeviceAsync(
            OrganizationId organizationId,
            TrackingDeviceId trackingDeviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignments.SingleOrDefault(assignment =>
                assignment.OrganizationId == organizationId
                && assignment.TrackingDeviceId == trackingDeviceId
                && assignment.IsActive));

        public Task<IReadOnlyCollection<DeviceAssignment>> ListByVehicleAsync(
            OrganizationId organizationId,
            VehicleId vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<DeviceAssignment>>(
                assignments.Where(assignment =>
                    assignment.OrganizationId == organizationId
                    && assignment.VehicleId == vehicleId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryLiveTrackingRepository(
        IEnumerable<LiveVehicleReadModel>? vehicles = null,
        IEnumerable<LiveVehicleTrailPointDto>? trail = null)
        : ILiveTrackingRepository
    {
        private readonly List<LiveVehicleReadModel> vehicles = vehicles?.ToList() ?? [];
        private readonly List<LiveVehicleTrailPointDto> trail = trail?.ToList() ?? [];

        public Task<IReadOnlyCollection<LiveVehicleReadModel>> ListVehiclesAsync(
            LiveVehicleQuery query,
            CancellationToken cancellationToken)
        {
            var result = vehicles
                .Where(vehicle => vehicle.OrganizationId == query.OrganizationId)
                .Where(vehicle => query.VehicleGroupId is null || vehicle.VehicleGroupId == query.VehicleGroupId)
                .Where(vehicle => query.Status is null
                    || string.Equals(vehicle.LatestStatus ?? LatestVehicleStateStatuses.Unknown, query.Status, StringComparison.OrdinalIgnoreCase))
                .Where(vehicle => query.Search is null
                    || Contains(vehicle.PlateNumber, query.Search)
                    || Contains(vehicle.Manufacturer, query.Search)
                    || Contains(vehicle.Model, query.Search)
                    || Contains(vehicle.DriverDisplayName, query.Search)
                    || Contains(vehicle.DeviceExternalDeviceId, query.Search))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<LiveVehicleReadModel>>(result);
        }

        public Task<LiveVehicleReadModel?> GetVehicleAsync(
            Guid organizationId,
            Guid vehicleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(vehicles.SingleOrDefault(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.VehicleId == vehicleId));

        public Task<IReadOnlyCollection<LiveVehicleTrailPointDto>> ListTrailAsync(
            LiveVehicleTrailQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<LiveVehicleTrailPointDto>>(
                trail.Take(query.Limit).ToArray());

        private static bool Contains(string? value, string search) =>
            value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
    }

    private sealed class InMemoryTripHistoryRepository(
        IEnumerable<TripHistoryReadModel>? trips = null,
        IEnumerable<TripRoutePointDto>? route = null)
        : ITripHistoryRepository
    {
        private readonly List<TripHistoryReadModel> trips = trips?.ToList() ?? [];
        private readonly List<TripRoutePointDto> route = route?.ToList() ?? [];

        public Task<IReadOnlyCollection<TripHistoryReadModel>> ListAsync(
            TripHistoryListQuery query,
            CancellationToken cancellationToken)
        {
            var results = trips
                .Where(trip => trip.OrganizationId == query.OrganizationId)
                .Where(trip => query.VehicleId is null || trip.VehicleId == query.VehicleId)
                .Where(trip => query.DriverId is null || trip.DriverId == query.DriverId)
                .Where(trip => query.VehicleGroupId is null || trip.VehicleGroupId == query.VehicleGroupId)
                .Where(trip => query.Status is null || trip.Status == query.Status)
                .Where(trip => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(trip.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<TripHistoryReadModel>>(results);
        }

        public Task<TripHistoryReadModel?> GetAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(trips.SingleOrDefault(trip =>
                trip.OrganizationId == organizationId
                && trip.TripId == tripId));
        }

        public Task<IReadOnlyCollection<TripRoutePointDto>> ListRouteAsync(
            Guid organizationId,
            Guid tripId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TripRoutePointDto>>(route.ToArray());
        }
    }

    private sealed class InMemoryVehicleActivityReportRepository(
        IEnumerable<VehicleActivityReportRow>? rows = null)
        : IVehicleActivityReportRepository
    {
        private readonly List<VehicleActivityReportRow> rows = rows?.ToList() ?? [];

        public Task<IReadOnlyCollection<VehicleActivityReportRow>> ListAsync(
            VehicleActivityReportQuery query,
            CancellationToken cancellationToken)
        {
            var results = rows
                .Where(row => query.VehicleGroupId is null || row.VehicleGroupId == query.VehicleGroupId)
                .Where(row => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(row.VehicleGroupId))
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<VehicleActivityReportRow>>(results);
        }
    }

    private sealed class InMemoryDashboardSummaryRepository(Guid? vehicleGroupId = null) : IDashboardSummaryRepository
    {
        public Task<DashboardSummaryDto> GetSummaryAsync(
            DashboardSummaryQuery query,
            CancellationToken cancellationToken)
        {
            var groupId = query.VehicleGroupId ?? vehicleGroupId ?? Guid.NewGuid();

            return Task.FromResult(new DashboardSummaryDto(
                DateTimeOffset.Parse("2026-07-18T08:00:00Z", CultureInfo.InvariantCulture),
                DateTimeOffset.Parse("2026-07-18T09:00:00Z", CultureInfo.InvariantCulture),
                [
                    new DashboardMetricDto("vehicles", "Vehicles", 12, "count", "/live"),
                    new DashboardMetricDto("activeTrips", "Active trips", 3, "count", $"/trips?vehicleGroupId={groupId:D}"),
                    new DashboardMetricDto("openAlerts", "Open alerts", 5, "count", $"/alerts?status=open&vehicleGroupId={groupId:D}"),
                    new DashboardMetricDto("distance", "Distance", 1200, "meters", "/reports"),
                    new DashboardMetricDto("idleTime", "Idle time", 900, "seconds", "/reports"),
                    new DashboardMetricDto("utilization", "Utilization", 87.5m, "percent", "/reports"),
                    new DashboardMetricDto("activeDrivers", "Active drivers", 9, "count", "/reports"),
                    new DashboardMetricDto("maintenanceDue", "Maintenance due", 0, "count", "/maintenance")
                ],
                [
                    new DashboardStatusCountDto("Moving", 7, "/live?status=Moving"),
                    new DashboardStatusCountDto("Idle", 2, "/live?status=Idle")
                ],
                new DashboardTripSummaryDto(3, 8, 1200, 87.5, $"/trips?vehicleGroupId={groupId:D}"),
                new DashboardAlertSummaryDto(5, 2, 1, $"/alerts?status=open&vehicleGroupId={groupId:D}"),
                new DashboardMaintenanceSummaryDto(0, 0, "/maintenance")));
        }
    }

    private sealed class InMemoryMaintenancePlanRepository(IEnumerable<MaintenancePlan>? maintenancePlans = null)
        : IMaintenancePlanRepository
    {
        private readonly List<MaintenancePlan> maintenancePlans = maintenancePlans?.ToList() ?? [];

        public Task AddAsync(MaintenancePlan maintenancePlan, CancellationToken cancellationToken)
        {
            maintenancePlans.Add(maintenancePlan);
            return Task.CompletedTask;
        }

        public Task<MaintenancePlan?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenancePlanId maintenancePlanId,
            CancellationToken cancellationToken) =>
            Task.FromResult(maintenancePlans.SingleOrDefault(plan =>
                plan.OrganizationId == organizationId && plan.Id == maintenancePlanId));

        public Task<IReadOnlyCollection<MaintenancePlan>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenancePlan>>(
                maintenancePlans
                    .Where(plan => plan.OrganizationId == organizationId && !plan.IsArchived)
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryMaintenanceRecordRepository(IEnumerable<MaintenanceRecord>? maintenanceRecords = null)
        : IMaintenanceRecordRepository
    {
        private readonly List<MaintenanceRecord> maintenanceRecords = maintenanceRecords?.ToList() ?? [];

        public Task AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken)
        {
            maintenanceRecords.Add(maintenanceRecord);
            return Task.CompletedTask;
        }

        public Task<MaintenanceRecord?> GetByIdAsync(
            OrganizationId organizationId,
            MaintenanceRecordId maintenanceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(maintenanceRecords.SingleOrDefault(record =>
                record.OrganizationId == organizationId && record.Id == maintenanceRecordId));

        public Task<IReadOnlyCollection<MaintenanceRecord>> ListByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<MaintenanceRecord>>(
                maintenanceRecords
                    .Where(record => record.OrganizationId == organizationId)
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryOrganizationSettingsRepository(string timezone)
        : IOrganizationSettingsRepository
    {
        public Task<OrganizationSettingsDto?> GetAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, "Test", timezone));

        public Task<OrganizationSettingsDto?> UpdateAsync(
            OrganizationId organizationId,
            string name,
            string defaultTimezone,
            CancellationToken cancellationToken) =>
            Task.FromResult<OrganizationSettingsDto?>(
                new OrganizationSettingsDto(organizationId.Value, name, defaultTimezone));
    }

    private sealed class InMemoryGeofenceRepository(IEnumerable<Geofence>? geofences = null)
        : IGeofenceRepository
    {
        private readonly List<Geofence> geofences = geofences?.ToList() ?? [];

        public Task AddAsync(Geofence geofence, CancellationToken cancellationToken)
        {
            geofences.Add(geofence);
            return Task.CompletedTask;
        }

        public Task<Geofence?> GetByIdAsync(
            OrganizationId organizationId,
            GeofenceId geofenceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(geofences.SingleOrDefault(geofence =>
                geofence.OrganizationId == organizationId
                && geofence.Id == geofenceId));

        public Task<IReadOnlyCollection<Geofence>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<Geofence>>(
                geofences.Where(geofence => geofence.OrganizationId == organizationId && !geofence.IsArchived).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryGeofenceEventHistoryRepository(
        IEnumerable<GeofenceEventHistoryReadModel>? events = null)
        : IGeofenceEventHistoryRepository
    {
        private readonly List<GeofenceEventHistoryReadModel> events = events?.ToList() ?? [];

        public Task<IReadOnlyCollection<GeofenceEventHistoryReadModel>> ListAsync(
            GeofenceEventHistoryQuery query,
            CancellationToken cancellationToken)
        {
            var results = events
                .Where(row => row.OrganizationId == query.OrganizationId)
                .Where(row => query.VehicleId is null || row.VehicleId == query.VehicleId)
                .Where(row => query.VehicleGroupId is null || row.VehicleGroupId == query.VehicleGroupId)
                .Where(row => query.GeofenceId is null || row.GeofenceId == query.GeofenceId)
                .Where(row => query.EventType is null || row.EventType == query.EventType)
                .Where(row => query.From is null || row.OccurredAt >= query.From)
                .Where(row => query.To is null || row.OccurredAt <= query.To)
                .Where(row => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(row.VehicleGroupId))
                .OrderByDescending(row => row.OccurredAt)
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<GeofenceEventHistoryReadModel>>(results);
        }
    }

    private sealed class InMemoryAlertRepository(IEnumerable<Alert>? alerts = null) : IAlertRepository
    {
        public List<Alert> Alerts { get; } = alerts?.ToList() ?? [];

        public Task AddAsync(Alert alert, CancellationToken cancellationToken)
        {
            Alerts.Add(alert);
            return Task.CompletedTask;
        }

        public Task<Alert?> GetByIdAsync(
            OrganizationId organizationId,
            AlertId alertId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.SingleOrDefault(alert =>
                alert.OrganizationId == organizationId
                && alert.Id == alertId));

        public Task<bool> ExistsBySourceAsync(
            OrganizationId organizationId,
            string sourceType,
            Guid sourceEventId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Alerts.Any(alert =>
                alert.OrganizationId == organizationId
                && alert.SourceType == sourceType
                && alert.SourceEventId == sourceEventId));

        public Task<bool> ExistsActiveWithinSuppressionWindowAsync(
            OrganizationId organizationId,
            AlertRuleId alertRuleId,
            VehicleId vehicleId,
            GeofenceId? geofenceId,
            string sourceType,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryAlertRuleRepository(IEnumerable<AlertRule>? alertRules = null) : IAlertRuleRepository
    {
        private readonly List<AlertRule> alertRules = alertRules?.ToList() ?? [];

        public Task AddAsync(AlertRule alertRule, CancellationToken cancellationToken)
        {
            alertRules.Add(alertRule);
            return Task.CompletedTask;
        }

        public Task<AlertRule?> GetByIdAsync(
            OrganizationId organizationId,
            AlertRuleId alertRuleId,
            CancellationToken cancellationToken) =>
            Task.FromResult(alertRules.SingleOrDefault(rule =>
                rule.OrganizationId == organizationId
                && rule.Id == alertRuleId));

        public Task<IReadOnlyCollection<AlertRule>> ListNonArchivedByOrganizationAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(
                alertRules.Where(rule => rule.OrganizationId == organizationId && !rule.IsArchived).ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveGeofenceRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(
                alertRules
                    .Where(rule =>
                        rule.OrganizationId == organizationId
                        && rule.RuleType == AlertRuleTypes.GeofenceEvent
                        && rule.Status == AlertRuleStatuses.Active
                        && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                    .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOverspeedRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(
                alertRules
                    .Where(rule =>
                        rule.OrganizationId == organizationId
                        && rule.RuleType == AlertRuleTypes.Overspeed
                        && rule.Status == AlertRuleStatuses.Active
                        && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                    .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveIdleRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(
                alertRules
                    .Where(rule =>
                        rule.OrganizationId == organizationId
                        && rule.RuleType == AlertRuleTypes.Idle
                        && rule.Status == AlertRuleStatuses.Active
                        && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                    .ToArray());

        public Task<IReadOnlyCollection<AlertRule>> ListActiveOfflineRulesForVehicleGroupAsync(
            OrganizationId organizationId,
            VehicleGroupId vehicleGroupId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertRule>>(
                alertRules
                    .Where(rule =>
                        rule.OrganizationId == organizationId
                        && rule.RuleType == AlertRuleTypes.Offline
                        && rule.Status == AlertRuleStatuses.Active
                        && rule.VehicleGroupAssignments.Any(assignment => assignment.VehicleGroupId == vehicleGroupId))
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryAlertReadRepository(List<Alert> alerts) : IAlertReadRepository
    {
        public Task<IReadOnlyCollection<AlertReadModel>> ListAsync(
            AlertListQuery query,
            CancellationToken cancellationToken)
        {
            var results = alerts
                .Where(alert => alert.OrganizationId.Value == query.OrganizationId)
                .Where(alert => query.Status is null || alert.Status == query.Status)
                .Where(alert => query.VehicleGroupId is null || alert.VehicleGroupId.Value == query.VehicleGroupId)
                .Where(alert => query.VehicleId is null || alert.VehicleId.Value == query.VehicleId)
                .Where(alert => query.SourceType is null || alert.SourceType == query.SourceType)
                .Where(alert => query.VehicleGroupIds.Count == 0 || query.VehicleGroupIds.Contains(alert.VehicleGroupId.Value))
                .Select(ToReadModel)
                .Take(query.Limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<AlertReadModel>>(results);
        }

        public Task<AlertReadModel?> GetAsync(
            Guid organizationId,
            Guid alertId,
            CancellationToken cancellationToken) =>
            Task.FromResult(alerts
                .Where(alert => alert.OrganizationId.Value == organizationId && alert.Id.Value == alertId)
                .Select(ToReadModel)
                .SingleOrDefault());

        private static AlertReadModel ToReadModel(Alert alert) =>
            new(
                alert.Id.Value,
                alert.OrganizationId.Value,
                alert.VehicleId.Value,
                alert.VehicleGroupId.Value,
                "FLT-ALERT",
                alert.GeofenceId?.Value,
                "Depot",
                "Operations",
                alert.SourceType,
                alert.SourceEventId,
                alert.AlertRuleId?.Value,
                alert.SourceTelemetryRecordId?.Value,
                alert.Title,
                alert.Severity,
                alert.Status,
                alert.OccurredAt,
                alert.Latitude,
                alert.Longitude,
                alert.CreatedAt,
                alert.UpdatedAt,
                alert.AcknowledgedAt,
                alert.AcknowledgedByUserId?.Value,
                alert.ResolvedAt,
                alert.ResolvedByUserId?.Value,
                alert.AssignedToUserId?.Value,
                alert.AssignedAt,
                alert.EscalationLevel,
                alert.EscalatedAt,
                alert.EscalatedByUserId?.Value,
                alert.Notes
                    .Select(note => new AlertNoteReadModel(
                        note.Id.Value,
                        note.AuthorUserId.Value,
                        note.Body,
                        note.CreatedAt))
                    .ToArray());
    }

    private sealed class InMemoryAlertAssigneeRepository(
        IEnumerable<AlertAssigneeDto>? assignees = null)
        : IAlertAssigneeRepository
    {
        private readonly List<AlertAssigneeDto> assignees = assignees?.ToList() ?? [];

        public Task<IReadOnlyCollection<AlertAssigneeDto>> ListActiveAsync(
            OrganizationId organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertAssigneeDto>>(assignees.ToArray());

        public Task<bool> ExistsActiveAsync(
            OrganizationId organizationId,
            UserId userId,
            CancellationToken cancellationToken) =>
            Task.FromResult(assignees.Any(assignee => assignee.UserId == userId.Value));
    }

    private sealed class InMemoryAlertNotificationRepository(
        IEnumerable<AlertNotification>? notifications = null)
        : IAlertNotificationRepository
    {
        private readonly List<AlertNotification> notifications = notifications?.ToList() ?? [];

        public Task AddAsync(AlertNotification notification, CancellationToken cancellationToken)
        {
            notifications.Add(notification);
            return Task.CompletedTask;
        }

        public Task<AlertNotification?> GetByIdAsync(
            OrganizationId organizationId,
            AlertNotificationId notificationId,
            CancellationToken cancellationToken) =>
            Task.FromResult(notifications.SingleOrDefault(notification =>
                notification.OrganizationId == organizationId
                && notification.Id == notificationId));

        public Task<IReadOnlyCollection<AlertNotification>> ListAsync(
            OrganizationId organizationId,
            UserId currentUserId,
            bool unreadOnly,
            int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<AlertNotification>>(
                notifications
                    .Where(notification => notification.OrganizationId == organizationId)
                    .Where(notification => notification.RecipientUserId is null
                        || notification.RecipientUserId == currentUserId)
                    .Where(notification => !unreadOnly || notification.Status == AlertNotificationStatuses.Unread)
                    .Take(limit)
                    .ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
