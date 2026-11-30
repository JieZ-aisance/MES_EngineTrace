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

        b.Property(x => x.Name).HasMaxLength(100);
        b.Property(x => x.Type);
        b.Property(x => x.Unit).HasMaxLength(20);
        b.Property(x => x.TextValue).HasMaxLength(20);

        // 整数 12 位 + 小数 6 位：够放 0.001 mm 级的尺寸和 cc/min 级的泄漏值
        b.Property(x => x.Value).HasPrecision(18, 6);
        b.Property(x => x.LowerLimit).HasPrecision(18, 6);
        b.Property(x => x.UpperLimit).HasPrecision(18, 6);

        b.Property(x => x.Result);
    }
}
