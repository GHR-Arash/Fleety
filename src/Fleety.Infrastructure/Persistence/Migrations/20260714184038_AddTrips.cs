using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "trips",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    DriverId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    EndTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastTelemetryAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastMovementAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DistanceMeters = table.Column<double>(type: "double precision", nullable: false),
                    RoutePointCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trips", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "trip_route_points",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TripId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceTelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    SpeedKph = table.Column<double>(type: "double precision", nullable: true),
                    HeadingDegrees = table.Column<double>(type: "double precision", nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trip_route_points", x => x.Id);
                    table.ForeignKey(
                        name: "FK_trip_route_points_trips_TripId",
                        column: x => x.TripId,
                        principalSchema: "fleety",
                        principalTable: "trips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_trip_route_points_TripId_Sequence",
                schema: "fleety",
                table: "trip_route_points",
                columns: new[] { "TripId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trip_route_points_TripId_SourceTelemetryRecordId",
                schema: "fleety",
                table: "trip_route_points",
                columns: new[] { "TripId", "SourceTelemetryRecordId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trips_OrganizationId_DriverId_StartedAt",
                schema: "fleety",
                table: "trips",
                columns: new[] { "OrganizationId", "DriverId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_trips_OrganizationId_StartedAt",
                schema: "fleety",
                table: "trips",
                columns: new[] { "OrganizationId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_trips_OrganizationId_VehicleId_EndedAt",
                schema: "fleety",
                table: "trips",
                columns: new[] { "OrganizationId", "VehicleId", "EndedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trip_route_points",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "trips",
                schema: "fleety");
        }
    }
}
