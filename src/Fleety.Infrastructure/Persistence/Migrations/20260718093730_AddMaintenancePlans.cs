using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenancePlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "maintenance_plans",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IntervalDays = table.Column<int>(type: "integer", nullable: true),
                    IntervalOdometerMeters = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    IntervalEngineHours = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_plans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_plan_vehicle_group_assignments",
                schema: "fleety",
                columns: table => new
                {
                    MaintenancePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleGroupId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_plan_vehicle_group_assignments", x => new { x.MaintenancePlanId, x.VehicleGroupId });
                    table.ForeignKey(
                        name: "FK_maintenance_plan_vehicle_group_assignments_maintenance_plan~",
                        column: x => x.MaintenancePlanId,
                        principalSchema: "fleety",
                        principalTable: "maintenance_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_plan_vehicle_group_assignments_VehicleGroupId",
                schema: "fleety",
                table: "maintenance_plan_vehicle_group_assignments",
                column: "VehicleGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_plans_OrganizationId_Name",
                schema: "fleety",
                table: "maintenance_plans",
                columns: new[] { "OrganizationId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_plans_OrganizationId_Status",
                schema: "fleety",
                table: "maintenance_plans",
                columns: new[] { "OrganizationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maintenance_plan_vehicle_group_assignments",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "maintenance_plans",
                schema: "fleety");
        }
    }
}
