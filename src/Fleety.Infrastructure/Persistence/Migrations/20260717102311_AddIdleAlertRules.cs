using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIdleAlertRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StatusChangedAt",
                schema: "fleety",
                table: "latest_vehicle_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE fleety.latest_vehicle_states SET \"StatusChangedAt\" = \"DeviceTimestamp\" WHERE \"StatusChangedAt\" IS NULL");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StatusChangedAt",
                schema: "fleety",
                table: "latest_vehicle_states",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdleThresholdSeconds",
                schema: "fleety",
                table: "alert_rules",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StatusChangedAt",
                schema: "fleety",
                table: "latest_vehicle_states");

            migrationBuilder.DropColumn(
                name: "IdleThresholdSeconds",
                schema: "fleety",
                table: "alert_rules");
        }
    }
}
