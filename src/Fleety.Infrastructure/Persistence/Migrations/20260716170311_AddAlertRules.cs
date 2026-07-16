using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "alert_rules",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RuleType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Severity = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    GeofenceEventMode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SuppressionWindowSeconds = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "alert_rule_vehicle_group_assignments",
                schema: "fleety",
                columns: table => new
                {
                    AlertRuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleGroupId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_rule_vehicle_group_assignments", x => new { x.AlertRuleId, x.VehicleGroupId });
                    table.ForeignKey(
                        name: "FK_alert_rule_vehicle_group_assignments_alert_rules_AlertRuleId",
                        column: x => x.AlertRuleId,
                        principalSchema: "fleety",
                        principalTable: "alert_rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_alert_rule_vehicle_group_assignments_VehicleGroupId",
                schema: "fleety",
                table: "alert_rule_vehicle_group_assignments",
                column: "VehicleGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_alert_rules_OrganizationId_Name",
                schema: "fleety",
                table: "alert_rules",
                columns: new[] { "OrganizationId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_alert_rules_OrganizationId_RuleType_Status",
                schema: "fleety",
                table: "alert_rules",
                columns: new[] { "OrganizationId", "RuleType", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alert_rule_vehicle_group_assignments",
                schema: "fleety");

            migrationBuilder.DropTable(
                name: "alert_rules",
                schema: "fleety");
        }
    }
}
