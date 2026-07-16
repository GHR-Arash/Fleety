using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPolygonGeofences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double>(
                name: "RadiusMeters",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AlterColumn<double>(
                name: "CenterLongitude",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AlterColumn<double>(
                name: "CenterLatitude",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.CreateTable(
                name: "geofence_polygon_vertices",
                schema: "fleety",
                columns: table => new
                {
                    GeofenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_geofence_polygon_vertices", x => new { x.GeofenceId, x.Sequence });
                    table.ForeignKey(
                        name: "FK_geofence_polygon_vertices_geofences_GeofenceId",
                        column: x => x.GeofenceId,
                        principalSchema: "fleety",
                        principalTable: "geofences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_geofence_polygon_vertices_GeofenceId",
                schema: "fleety",
                table: "geofence_polygon_vertices",
                column: "GeofenceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "geofence_polygon_vertices",
                schema: "fleety");

            migrationBuilder.AlterColumn<double>(
                name: "RadiusMeters",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "CenterLongitude",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "CenterLatitude",
                schema: "fleety",
                table: "geofences",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);
        }
    }
}
