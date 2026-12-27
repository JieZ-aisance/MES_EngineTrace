using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class EngineBlockConfiguration : IEntityTypeConfiguration<EngineBlock>
{
    public void Configure(EntityTypeBuilder<EngineBlock> b)
    {
        // SN 全厂唯一：Application 层生成前会先查，这里是最后一道保险
        b.Property(x => x.SerialNumber).HasMaxLength(EngineBlock.SerialNumberMaxLength);
        b.HasIndex(x => x.SerialNumber).IsUnique();

        b.Property(x => x.CastingBatchNumber).HasMaxLength(EngineBlock.CastingBatchNumberMaxLength);
        b.HasIndex(x => x.CastingBatchNumber);   // 按毛坯批次反查缸体（追溯常用）

        b.Property(x => x.RackNumber).HasMaxLength(EngineBlock.RackNumberMaxLength);
        b.Property(x => x.Status);

        b.HasOne<WorkOrder>().WithMany().HasForeignKey(x => x.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Routing>().WithMany().HasForeignKey(x => x.RoutingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.ScrappedByEmployeeId).OnDelete(DeleteBehavior.Restrict);

        // 聚合内部：缸体 → 工序记录。外键 engine_block_id 只存在数据库里，领域类不需要知道
        b.HasMany(x => x.Operations)
            .WithOne()
            .HasForeignKey("EngineBlockId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // 读缸体时总是带上完整履历：聚合要整体加载，规则才判断得对（如防跳序要看全部记录）
        b.Navigation(x => x.Operations)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        // 并发控制：同一块缸体被两个请求同时修改时，后保存的一方失败
        b.Property<uint>("Version").IsRowVersion();
    }
}
