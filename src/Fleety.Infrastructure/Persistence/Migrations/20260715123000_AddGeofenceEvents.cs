using System;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(FleetyDbContext))]
    [Migration("20260715123000_AddGeofenceEvents")]
    public partial class AddGeofenceEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "geofence_events",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    GeofenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_geofence_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "geofence_vehicle_states",
                schema: "fleety",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    GeofenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastTelemetryAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsInside = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_geofence_vehicle_states",
                        x => new { x.OrganizationId, x.VehicleId, x.GeofenceId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_geofence_events_OrganizationId_GeofenceId_OccurredAt",
                schema: "fleety",
                table: "geofence_events",
                columns: new[] { "OrganizationId", "GeofenceId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_geofence_events_OrganizationId_VehicleId_OccurredAt",
                schema: "fleety",
                table: "geofence_events",
                columns: new[] { "OrganizationId", "VehicleId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_geofence_vehicle_states_OrganizationId_GeofenceId_LastTelemetryAt",
                schema: "fleety",
                table: "geofence_vehicle_states",
                columns: new[] { "OrganizationId", "GeofenceId", "LastTelemetryAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "geofence_events",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "geofence_vehicle_states",
                schema: "fleety");
        }
    }
}
