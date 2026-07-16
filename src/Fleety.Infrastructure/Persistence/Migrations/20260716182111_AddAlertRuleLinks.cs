using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertRuleLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AlertRuleId",
                schema: "fleety",
                table: "alerts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_alerts_OrganizationId_AlertRuleId_VehicleId_GeofenceId_Sour~",
                schema: "fleety",
                table: "alerts",
                columns: new[] { "OrganizationId", "AlertRuleId", "VehicleId", "GeofenceId", "SourceType", "Status", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_alerts_OrganizationId_AlertRuleId_VehicleId_GeofenceId_Sour~",
                schema: "fleety",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "AlertRuleId",
                schema: "fleety",
                table: "alerts");
        }
    }
}
