using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class ProcessParameterConfiguration : IEntityTypeConfiguration<ProcessParameter>
{
    public void Configure(EntityTypeBuilder<ProcessParameter> b)
    {
        // 数据库层再保证一次"数值和文本二选一"，防止有人绕过领域层直接写库
        b.ToTable("process_parameters", t =>
            t.HasCheckConstraint("ck_process_parameters_value_xor_text", "(value IS NULL) <> (text_value IS NULL)"));

        b.Property(x => x.Name).HasMaxLength(ProcessParameter.NameMaxLength);
        b.Property(x => x.Type);
        b.Property(x => x.Unit).HasMaxLength(ProcessParameter.UnitMaxLength);
        b.Property(x => x.TextValue).HasMaxLength(ProcessParameter.TextValueMaxLength);

        // 整数 12 位 + 小数 6 位：够放 0.001 mm 级的尺寸和 cc/min 级的泄漏值
        b.Property(x => x.Value).HasPrecision(18, 6);
        b.Property(x => x.LowerLimit).HasPrecision(18, 6);
        b.Property(x => x.UpperLimit).HasPrecision(18, 6);

        b.Property(x => x.Result);

        // 同一条工序记录里参数名称不重复：领域层按参数规格逐个生成，规格名称在工序内本来就唯一（R16）
        // 数据库再兜底一次，和 operation_records 的 (engine_block_id, operation_code) 唯一约束是同一个思路
        b.HasIndex("OperationRecordId", nameof(ProcessParameter.Name)).IsUnique();
    }
}
