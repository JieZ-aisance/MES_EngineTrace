using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProcessParameterNameUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_process_parameters_operation_record_id",
                table: "process_parameters");

            migrationBuilder.CreateIndex(
                name: "ix_process_parameters_operation_record_id_name",
                table: "process_parameters",
                columns: new[] { "operation_record_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_process_parameters_operation_record_id_name",
                table: "process_parameters");

            migrationBuilder.CreateIndex(
                name: "ix_process_parameters_operation_record_id",
                table: "process_parameters",
                column: "operation_record_id");
        }
    }
}
