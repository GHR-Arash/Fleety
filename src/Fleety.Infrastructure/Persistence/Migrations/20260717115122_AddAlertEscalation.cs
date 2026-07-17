using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertEscalation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EscalatedAt",
                schema: "fleety",
                table: "alerts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EscalatedByUserId",
                schema: "fleety",
                table: "alerts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EscalationLevel",
                schema: "fleety",
                table: "alerts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_alerts_OrganizationId_EscalationLevel_Status",
                schema: "fleety",
                table: "alerts",
                columns: new[] { "OrganizationId", "EscalationLevel", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_alerts_OrganizationId_EscalationLevel_Status",
                schema: "fleety",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "EscalatedAt",
                schema: "fleety",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "EscalatedByUserId",
                schema: "fleety",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "EscalationLevel",
                schema: "fleety",
                table: "alerts");
        }
    }
}
