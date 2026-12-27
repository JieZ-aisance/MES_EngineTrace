using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SplitEmployeeName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "name",
                table: "employees",
                newName: "given_name");

            migrationBuilder.AddColumn<string>(
                name: "family_name",
                table: "employees",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "family_name",
                table: "employees");

            migrationBuilder.RenameColumn(
                name: "given_name",
                table: "employees",
                newName: "name");
        }
    }
}
