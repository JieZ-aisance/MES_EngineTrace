using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "employees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_employees", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "equipment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_equipment", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "routings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_routings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "routing_operations",
                columns: table => new
                {
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    routing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    recording_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_routing_operations", x => new { x.routing_id, x.sequence });
                    table.ForeignKey(
                        name: "fk_routing_operations_routings_routing_id",
                        column: x => x.routing_id,
                        principalTable: "routings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "work_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    product_model = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    planned_quantity = table.Column<int>(type: "integer", nullable: false),
                    routing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    released_quantity = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_work_orders_routings_routing_id",
                        column: x => x.routing_id,
                        principalTable: "routings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "engine_blocks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    serial_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    casting_batch_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    routing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    rack_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    scrapped_by_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    scrapped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_engine_blocks", x => x.id);
                    table.ForeignKey(
                        name: "fk_engine_blocks_employees_scrapped_by_employee_id",
                        column: x => x.scrapped_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_engine_blocks_routings_routing_id",
                        column: x => x.routing_id,
                        principalTable: "routings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_engine_blocks_work_orders_work_order_id",
                        column: x => x.work_order_id,
                        principalTable: "work_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operation_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    recording_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    result = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    engine_block_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operation_records", x => x.id);
                    table.ForeignKey(
                        name: "fk_operation_records_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_operation_records_engine_blocks_engine_block_id",
                        column: x => x.engine_block_id,
                        principalTable: "engine_blocks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_operation_records_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "process_parameters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    text_value = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    lower_limit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    upper_limit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    result = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    operation_record_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_process_parameters", x => x.id);
                    table.CheckConstraint("ck_process_parameters_value_xor_text", "(value IS NULL) <> (text_value IS NULL)");
                    table.ForeignKey(
                        name: "fk_process_parameters_operation_records_operation_record_id",
                        column: x => x.operation_record_id,
                        principalTable: "operation_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_employees_employee_number",
                table: "employees",
                column: "employee_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_engine_blocks_casting_batch_number",
                table: "engine_blocks",
                column: "casting_batch_number");

            migrationBuilder.CreateIndex(
                name: "ix_engine_blocks_routing_id",
                table: "engine_blocks",
                column: "routing_id");

            migrationBuilder.CreateIndex(
                name: "ix_engine_blocks_scrapped_by_employee_id",
                table: "engine_blocks",
                column: "scrapped_by_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_engine_blocks_serial_number",
                table: "engine_blocks",
                column: "serial_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_engine_blocks_work_order_id",
                table: "engine_blocks",
                column: "work_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_equipment_code",
                table: "equipment",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operation_records_employee_id",
                table: "operation_records",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_operation_records_engine_block_id_operation_code",
                table: "operation_records",
                columns: new[] { "engine_block_id", "operation_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operation_records_equipment_id",
                table: "operation_records",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_process_parameters_operation_record_id",
                table: "process_parameters",
                column: "operation_record_id");

            migrationBuilder.CreateIndex(
                name: "ix_routing_operations_routing_id_operation_code",
                table: "routing_operations",
                columns: new[] { "routing_id", "operation_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_routings_code",
                table: "routings",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_order_number",
                table: "work_orders",
                column: "order_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_routing_id",
                table: "work_orders",
                column: "routing_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "process_parameters");

            migrationBuilder.DropTable(
                name: "routing_operations");

            migrationBuilder.DropTable(
                name: "operation_records");

            migrationBuilder.DropTable(
                name: "engine_blocks");

            migrationBuilder.DropTable(
                name: "equipment");

            migrationBuilder.DropTable(
                name: "employees");

            migrationBuilder.DropTable(
                name: "work_orders");

            migrationBuilder.DropTable(
                name: "routings");
        }
    }
}
