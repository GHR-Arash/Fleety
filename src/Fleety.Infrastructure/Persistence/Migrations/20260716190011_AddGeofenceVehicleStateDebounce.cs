using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGeofenceVehicleStateDebounce : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PendingIsInside",
                schema: "fleety",
                table: "geofence_vehicle_states",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PendingSince",
                schema: "fleety",
                table: "geofence_vehicle_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PendingTelemetryRecordId",
                schema: "fleety",
                table: "geofence_vehicle_states",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PendingIsInside",
                schema: "fleety",
                table: "geofence_vehicle_states");

            migrationBuilder.DropColumn(
                name: "PendingSince",
                schema: "fleety",
                table: "geofence_vehicle_states");

            migrationBuilder.DropColumn(
                name: "PendingTelemetryRecordId",
                schema: "fleety",
                table: "geofence_vehicle_states");
        }
    }
}
