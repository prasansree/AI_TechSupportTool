using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TechSupportApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialWarehouseSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "wcs");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "error_codes",
                schema: "wcs",
                columns: table => new
                {
                    error_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    error_description = table.Column<string>(type: "text", nullable: false),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("error_codes_pkey", x => x.error_code);
                });

            migrationBuilder.CreateTable(
                name: "knowledge_documents",
                schema: "wcs",
                columns: table => new
                {
                    document_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    document_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    document_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    uploaded_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    uploaded_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("knowledge_documents_pkey", x => x.document_id);
                });

            migrationBuilder.CreateTable(
                name: "load_type",
                schema: "wcs",
                columns: table => new
                {
                    load_type_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    load_type_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("load_type_pkey", x => x.load_type_id);
                });

            migrationBuilder.CreateTable(
                name: "location_master",
                schema: "wcs",
                columns: table => new
                {
                    location_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    location_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    zone_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    aisle_no = table.Column<int>(type: "integer", nullable: true),
                    level_no = table.Column<int>(type: "integer", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("location_master_pkey", x => x.location_id);
                });

            migrationBuilder.CreateTable(
                name: "shuttle_master",
                schema: "wcs",
                columns: table => new
                {
                    shuttle_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    shuttle_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    firmware_version = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    battery_health = table.Column<int>(type: "integer", nullable: true),
                    last_maintenance_date = table.Column<DateOnly>(type: "date", nullable: true),
                    total_operational_hours = table.Column<int>(type: "integer", nullable: true, defaultValue: 0),
                    active_flag = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("shuttle_master_pkey", x => x.shuttle_id);
                    table.CheckConstraint("shuttle_master_battery_health_check", "battery_health BETWEEN 0 AND 100");
                });

            migrationBuilder.CreateTable(
                name: "document_chunks",
                schema: "wcs",
                columns: table => new
                {
                    chunk_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    document_id = table.Column<long>(type: "bigint", nullable: false),
                    chunk_text = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(1536)", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("document_chunks_pkey", x => x.chunk_id);
                    table.ForeignKey(
                        name: "fk_chunk_document",
                        column: x => x.document_id,
                        principalSchema: "wcs",
                        principalTable: "knowledge_documents",
                        principalColumn: "document_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shuttle_events",
                schema: "wcs",
                columns: table => new
                {
                    event_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    shuttle_id = table.Column<long>(type: "bigint", nullable: false),
                    error_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    event_timestamp = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    event_description = table.Column<string>(type: "text", nullable: true),
                    resolved_flag = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    resolved_timestamp = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("shuttle_events_pkey", x => x.event_id);
                    table.ForeignKey(
                        name: "fk_event_error",
                        column: x => x.error_code,
                        principalSchema: "wcs",
                        principalTable: "error_codes",
                        principalColumn: "error_code");
                    table.ForeignKey(
                        name: "fk_event_shuttle",
                        column: x => x.shuttle_id,
                        principalSchema: "wcs",
                        principalTable: "shuttle_master",
                        principalColumn: "shuttle_id");
                });

            migrationBuilder.CreateTable(
                name: "shuttle_telemetry",
                schema: "wcs",
                columns: table => new
                {
                    telemetry_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    shuttle_id = table.Column<long>(type: "bigint", nullable: false),
                    location_id = table.Column<long>(type: "bigint", nullable: false),
                    temperature_c = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    motor_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    alarm_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    battery_level = table.Column<int>(type: "integer", nullable: true),
                    load_type_id = table.Column<int>(type: "integer", nullable: true),
                    load_weight_kg = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    shuttle_speed = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    shuttle_direction = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    motor_temperature_c = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    door_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    emergency_stop_activated = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    last_position_update = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    communication_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    communication_signal_strength = table.Column<int>(type: "integer", nullable: true),
                    operating_mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    hours_since_last_maintenance = table.Column<int>(type: "integer", nullable: true),
                    temperature_warning_level = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    shuttle_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    error_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("shuttle_telemetry_pkey", x => x.telemetry_id);
                    table.CheckConstraint("shuttle_telemetry_battery_level_check", "battery_level BETWEEN 0 AND 100");
                    table.CheckConstraint("shuttle_telemetry_communication_signal_strength_check", "communication_signal_strength BETWEEN 0 AND 100");
                    table.CheckConstraint("shuttle_telemetry_load_weight_kg_check", "load_weight_kg >= 0");
                    table.CheckConstraint("shuttle_telemetry_shuttle_speed_check", "shuttle_speed >= 0");
                    table.ForeignKey(
                        name: "fk_telemetry_error",
                        column: x => x.error_code,
                        principalSchema: "wcs",
                        principalTable: "error_codes",
                        principalColumn: "error_code");
                    table.ForeignKey(
                        name: "fk_telemetry_load_type",
                        column: x => x.load_type_id,
                        principalSchema: "wcs",
                        principalTable: "load_type",
                        principalColumn: "load_type_id");
                    table.ForeignKey(
                        name: "fk_telemetry_location",
                        column: x => x.location_id,
                        principalSchema: "wcs",
                        principalTable: "location_master",
                        principalColumn: "location_id");
                    table.ForeignKey(
                        name: "fk_telemetry_shuttle",
                        column: x => x.shuttle_id,
                        principalSchema: "wcs",
                        principalTable: "shuttle_master",
                        principalColumn: "shuttle_id");
                });

            migrationBuilder.InsertData(
                schema: "wcs",
                table: "load_type",
                columns: new[] { "load_type_id", "load_type_name" },
                values: new object[,]
                {
                    { 1, "None" },
                    { 2, "Pallet" },
                    { 3, "Carton" },
                    { 4, "Tray" }
                });

            migrationBuilder.InsertData(
                schema: "wcs",
                table: "location_master",
                columns: new[] { "location_id", "aisle_no", "level_no", "location_code", "zone_code" },
                values: new object[,]
                {
                    { 1L, 7, 1, "LOC-C-07", "C" },
                    { 2L, 7, 1, "LOC-D-07", "D" }
                });

            migrationBuilder.InsertData(
                schema: "wcs",
                table: "shuttle_master",
                columns: new[] { "shuttle_id", "active_flag", "battery_health", "firmware_version", "last_maintenance_date", "shuttle_code", "total_operational_hours" },
                values: new object[,]
                {
                    { 1L, true, 93, "v1.2.4", new DateOnly(2026, 11, 26), "SHUTTLE-006", 3791 },
                    { 2L, true, 96, "v1.2.3", new DateOnly(2026, 11, 26), "SHUTTLE-008", 2302 }
                });

            migrationBuilder.CreateIndex(
                name: "idx_document_embedding",
                schema: "wcs",
                table: "document_chunks",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "ivfflat")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" })
                .Annotation("Npgsql:StorageParameter:lists", 100);

            migrationBuilder.CreateIndex(
                name: "IX_document_chunks_document_id",
                schema: "wcs",
                table: "document_chunks",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "load_type_load_type_name_key",
                schema: "wcs",
                table: "load_type",
                column: "load_type_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_location_code",
                schema: "wcs",
                table: "location_master",
                column: "location_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_events_error",
                schema: "wcs",
                table: "shuttle_events",
                column: "error_code");

            migrationBuilder.CreateIndex(
                name: "idx_events_shuttle",
                schema: "wcs",
                table: "shuttle_events",
                column: "shuttle_id");

            migrationBuilder.CreateIndex(
                name: "idx_events_timestamp",
                schema: "wcs",
                table: "shuttle_events",
                column: "event_timestamp",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "idx_shuttle_code",
                schema: "wcs",
                table: "shuttle_master",
                column: "shuttle_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_alarm_status",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "alarm_status");

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_last_update",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "last_position_update",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_location",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_shuttle",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "shuttle_id");

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_shuttle_time",
                schema: "wcs",
                table: "shuttle_telemetry",
                columns: new[] { "shuttle_id", "last_position_update" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "idx_telemetry_status",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "shuttle_status");

            migrationBuilder.CreateIndex(
                name: "IX_shuttle_telemetry_error_code",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "error_code");

            migrationBuilder.CreateIndex(
                name: "IX_shuttle_telemetry_load_type_id",
                schema: "wcs",
                table: "shuttle_telemetry",
                column: "load_type_id");

            // EF maps views for queries but does not generate their creation SQL.
            migrationBuilder.Sql("""
                CREATE VIEW wcs.vw_current_shuttle_status AS
                SELECT s.shuttle_code, l.location_code, t.temperature_c,
                       t.motor_status, t.alarm_status, t.battery_level,
                       t.shuttle_speed, t.shuttle_direction, t.shuttle_status,
                       t.communication_status, t.last_position_update
                FROM wcs.shuttle_telemetry t
                INNER JOIN wcs.shuttle_master s ON s.shuttle_id = t.shuttle_id
                INNER JOIN wcs.location_master l ON l.location_id = t.location_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW wcs.vw_current_shuttle_status;");

            migrationBuilder.DropTable(
                name: "document_chunks",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "shuttle_events",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "shuttle_telemetry",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "knowledge_documents",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "error_codes",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "load_type",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "location_master",
                schema: "wcs");

            migrationBuilder.DropTable(
                name: "shuttle_master",
                schema: "wcs");
        }
    }
}
