using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "device_assignments",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrackingDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_assignments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "driver_assignments",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    DriverId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_assignments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_device_assignments_OrganizationId_TrackingDeviceId_EndedAt",
                schema: "fleety",
                table: "device_assignments",
                columns: new[] { "OrganizationId", "TrackingDeviceId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_device_assignments_OrganizationId_VehicleId_EndedAt",
                schema: "fleety",
                table: "device_assignments",
                columns: new[] { "OrganizationId", "VehicleId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_driver_assignments_OrganizationId_DriverId_EndedAt",
                schema: "fleety",
                table: "driver_assignments",
                columns: new[] { "OrganizationId", "DriverId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_driver_assignments_OrganizationId_VehicleId_EndedAt",
                schema: "fleety",
                table: "driver_assignments",
                columns: new[] { "OrganizationId", "VehicleId", "EndedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "device_assignments",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "driver_assignments",
                schema: "fleety");
        }
    }
}
