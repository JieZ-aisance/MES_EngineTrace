using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class RoutingConfiguration : IEntityTypeConfiguration<Routing>
{
    public void Configure(EntityTypeBuilder<Routing> b)
    {
        b.Property(x => x.Code).HasMaxLength(50);
        b.HasIndex(x => x.Code).IsUnique();

        b.Property(x => x.Name).HasMaxLength(100);

        // RoutingOperation 是值对象，没有自己的 Id：作为 Routing 的"从属类型"存在单独的表里，
        // 主键是 (routing_id, sequence)，随 Routing 一起读写
        b.OwnsMany(x => x.Operations, o =>
        {
            o.ToTable("routing_operations");
            o.WithOwner().HasForeignKey("RoutingId");
            o.HasKey("RoutingId", nameof(RoutingOperation.Sequence));

            // 顺序号是工艺定的（10、20、30…），不能让数据库自增
            o.Property(x => x.Sequence).ValueGeneratedNever();
            o.Property(x => x.OperationCode).HasMaxLength(20);
            o.Property(x => x.Name).HasMaxLength(100);
            o.Property(x => x.RecordingMode);

            o.HasIndex("RoutingId", nameof(RoutingOperation.OperationCode)).IsUnique();
        });

        // 集合只有只读属性，EF 通过私有字段 _operations 读写
        b.Navigation(x => x.Operations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
