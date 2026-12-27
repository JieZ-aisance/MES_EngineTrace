using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineTrace.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoutingOperationEquipmentType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 已有的路线工序没有设备类型，不能直接加一个必填列（EF 默认会填空字符串，读回来不是合法的枚举值）
            // 所以分三步：先加可空列 → 按工序编号补上设备类型 → 再改成必填
            migrationBuilder.AddColumn<string>(
                name: "equipment_type",
                table: "routing_operations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // 对应关系见 docs/DomainAnalysis.md 的 EquipmentType 表（Phase 1 只有一条路线 EB-HR10-V1）
            migrationBuilder.Sql("""
                UPDATE routing_operations SET equipment_type = CASE operation_code
                    WHEN 'OP50'  THEN 'Washer'
                    WHEN 'OP140' THEN 'Washer'
                    WHEN 'OP60'  THEN 'LeakTester'
                    WHEN 'OP160' THEN 'LeakTester'
                    WHEN 'OP70'  THEN 'TighteningMachine'
                    WHEN 'OP80'  THEN 'RougheningMachine'
                    WHEN 'OP90'  THEN 'CoatingMachine'
                    WHEN 'OP130' THEN 'HoningMachine'
                    WHEN 'OP150' THEN 'MeasuringStation'
                    WHEN 'OP170' THEN 'InspectionStation'
                    WHEN 'OP180' THEN 'ScanStation'
                    ELSE 'MachiningCenter'
                END;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "equipment_type",
                table: "routing_operations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "equipment_type",
                table: "routing_operations");
        }
    }
}
