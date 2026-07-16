using System;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(FleetyDbContext))]
    [Migration("20260715120000_AddGeofences")]
    public partial class AddGeofences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "geofences",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ShapeType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CenterLatitude = table.Column<double>(type: "double precision", nullable: false),
                    CenterLongitude = table.Column<double>(type: "double precision", nullable: false),
                    RadiusMeters = table.Column<double>(type: "double precision", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_geofences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "geofence_vehicle_group_assignments",
                schema: "fleety",
                columns: table => new
                {
                    GeofenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleGroupId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_geofence_vehicle_group_assignments",
                        x => new { x.GeofenceId, x.VehicleGroupId });
                    table.ForeignKey(
                        name: "FK_geofence_vehicle_group_assignments_geofences_GeofenceId",
                        column: x => x.GeofenceId,
                        principalSchema: "fleety",
                        principalTable: "geofences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_geofence_vehicle_group_assignments_VehicleGroupId",
                schema: "fleety",
                table: "geofence_vehicle_group_assignments",
                column: "VehicleGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_geofences_OrganizationId_Name",
                schema: "fleety",
                table: "geofences",
                columns: new[] { "OrganizationId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_geofences_OrganizationId_Status",
                schema: "fleety",
                table: "geofences",
                columns: new[] { "OrganizationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "geofence_vehicle_group_assignments",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "geofences",
                schema: "fleety");
        }
    }
}
