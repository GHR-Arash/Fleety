using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(FleetyDbContext))]
    [Migration("20260716201011_AddOverspeedAlertRules")]
    public partial class AddOverspeedAlertRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "SpeedThresholdKph",
                schema: "fleety",
                table: "alert_rules",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpeedThresholdKph",
                schema: "fleety",
                table: "alert_rules");
        }
    }
}
