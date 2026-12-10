using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParameterSpecPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "position",
                table: "routing_operation_parameters",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "position",
                table: "routing_operation_parameters");
        }
    }
}
