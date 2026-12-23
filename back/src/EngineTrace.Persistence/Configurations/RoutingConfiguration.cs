using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class RoutingConfiguration : IEntityTypeConfiguration<Routing>
{
    public void Configure(EntityTypeBuilder<Routing> b)
    {
        b.Property(x => x.Code).HasMaxLength(Routing.CodeMaxLength);
        b.HasIndex(x => x.Code).IsUnique();

        b.Property(x => x.Name).HasMaxLength(Routing.NameMaxLength);

        // RoutingOperation 是值对象，没有自己的 Id：作为 Routing 的"从属类型"存在单独的表里，
        // 主键是 (routing_id, sequence)，随 Routing 一起读写
        b.OwnsMany(x => x.Operations, o =>//什么是OwnedNavigationBuilder？简单来说是构建routingoperation这张表的构建器么？就像是EntityTypeBuilder构建routing这个实体
        {
            o.ToTable("routing_operations");
            o.WithOwner().HasForeignKey("RoutingId");
            o.HasKey("RoutingId", nameof(RoutingOperation.Sequence));

            // 顺序号是工艺定的（10、20、30…），不能让数据库自增
            o.Property(x => x.Sequence).ValueGeneratedNever();
            o.Property(x => x.OperationCode).HasMaxLength(RoutingOperation.OperationCodeMaxLength);
            o.Property(x => x.Name).HasMaxLength(RoutingOperation.NameMaxLength);
            o.Property(x => x.EquipmentType);
            o.Property(x => x.RecordingMode);

            o.HasIndex("RoutingId", nameof(RoutingOperation.OperationCode)).IsUnique();

            // ParameterSpec 也是值对象，从属于工序：单独一张表，主键 (routing_id, operation_sequence, name)
            // 名称在同一道工序内唯一，和 RoutingOperation 里的检查一致
            o.OwnsMany(x => x.Parameters, p =>//和值对象routingoperation同理
            {
                p.ToTable("routing_operation_parameters");
                p.WithOwner().HasForeignKey("RoutingId", "OperationSequence");
                p.HasKey("RoutingId", "OperationSequence", nameof(ParameterSpec.Name));

                p.Property(x => x.Name).HasMaxLength(ParameterSpec.NameMaxLength);
                p.Property(x => x.Type);
                p.Property(x => x.Unit).HasMaxLength(ParameterSpec.UnitMaxLength);
                p.Property(x => x.LowerLimit).HasPrecision(18, 6);
                p.Property(x => x.UpperLimit).HasPrecision(18, 6);
            });

            o.Navigation(x => x.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        // 集合只有只读属性，EF 通过私有字段 _operations 读写
        b.Navigation(x => x.Operations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
