using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fleety.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTelemetryRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telemetry_records",
                schema: "fleety",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrackingDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    DeviceTimestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    AccuracyMeters = table.Column<double>(type: "double precision", nullable: true),
                    SpeedKph = table.Column<double>(type: "double precision", nullable: true),
                    HeadingDegrees = table.Column<double>(type: "double precision", nullable: true),
                    AltitudeMeters = table.Column<double>(type: "double precision", nullable: true),
                    IgnitionOn = table.Column<bool>(type: "boolean", nullable: true),
                    OdometerMeters = table.Column<long>(type: "bigint", nullable: true),
                    EngineHoursSeconds = table.Column<long>(type: "bigint", nullable: true),
                    RawPayloadRef = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ValidationStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telemetry_records", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telemetry_records_OrganizationId_TrackingDeviceId_DeviceTim~",
                schema: "fleety",
                table: "telemetry_records",
                columns: new[] { "OrganizationId", "TrackingDeviceId", "DeviceTimestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_telemetry_records_OrganizationId_TrackingDeviceId_Idempoten~",
                schema: "fleety",
                table: "telemetry_records",
                columns: new[] { "OrganizationId", "TrackingDeviceId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telemetry_records_OrganizationId_VehicleId_DeviceTimestamp",
                schema: "fleety",
                table: "telemetry_records",
                columns: new[] { "OrganizationId", "VehicleId", "DeviceTimestamp" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telemetry_records",
                schema: "fleety");
        }
    }
}
