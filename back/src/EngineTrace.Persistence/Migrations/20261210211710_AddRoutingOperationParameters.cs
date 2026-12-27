using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoutingOperationParameters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "routing_operation_parameters",
                columns: table => new
                {
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    routing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_sequence = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    lower_limit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    upper_limit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_routing_operation_parameters", x => new { x.routing_id, x.operation_sequence, x.name });
                    table.ForeignKey(
                        name: "fk_routing_operation_parameters_routing_operations_routing_id_",
                        columns: x => new { x.routing_id, x.operation_sequence },
                        principalTable: "routing_operations",
                        principalColumns: new[] { "routing_id", "sequence" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "routing_operation_parameters");
        }
    }
}
