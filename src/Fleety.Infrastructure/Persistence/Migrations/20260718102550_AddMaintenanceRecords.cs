using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextDueAt",
                schema: "fleety",
                table: "maintenance_plans",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NextDueEngineHours",
                schema: "fleety",
                table: "maintenance_plans",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NextDueOdometerMeters",
                schema: "fleety",
                table: "maintenance_plans",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "maintenance_records",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenancePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedOdometerMeters = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    CompletedEngineHours = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    CostAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_records_maintenance_plans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalSchema: "fleety",
                        principalTable: "maintenance_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_records_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "fleety",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_maintenance_records_vehicle_groups_VehicleGroupId",
                        column: x => x.VehicleGroupId,
                        principalSchema: "fleety",
                        principalTable: "vehicle_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_records_vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalSchema: "fleety",
                        principalTable: "vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_MaintenancePlanId",
                schema: "fleety",
                table: "maintenance_records",
                column: "MaintenancePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_OrganizationId_MaintenancePlanId",
                schema: "fleety",
                table: "maintenance_records",
                columns: new[] { "OrganizationId", "MaintenancePlanId" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_OrganizationId_Status_ScheduledAt",
                schema: "fleety",
                table: "maintenance_records",
                columns: new[] { "OrganizationId", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_OrganizationId_VehicleGroupId_Status",
                schema: "fleety",
                table: "maintenance_records",
                columns: new[] { "OrganizationId", "VehicleGroupId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_VehicleGroupId",
                schema: "fleety",
                table: "maintenance_records",
                column: "VehicleGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_VehicleId",
                schema: "fleety",
                table: "maintenance_records",
                column: "VehicleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maintenance_records",
                schema: "fleety");

            migrationBuilder.DropColumn(
                name: "NextDueAt",
                schema: "fleety",
                table: "maintenance_plans");

            migrationBuilder.DropColumn(
                name: "NextDueEngineHours",
                schema: "fleety",
                table: "maintenance_plans");

            migrationBuilder.DropColumn(
                name: "NextDueOdometerMeters",
                schema: "fleety",
                table: "maintenance_plans");
        }
    }
}
