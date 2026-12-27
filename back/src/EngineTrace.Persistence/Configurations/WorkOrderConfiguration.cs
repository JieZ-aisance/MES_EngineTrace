using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> b)
    {
        b.Property(x => x.OrderNumber).HasMaxLength(WorkOrder.OrderNumberMaxLength);
        b.HasIndex(x => x.OrderNumber).IsUnique();

        b.Property(x => x.ProductModel).HasMaxLength(WorkOrder.ProductModelMaxLength);

        // 跨聚合只存 Id，但数据库里仍加外键，防止引用不存在的路线
        b.HasOne<Routing>().WithMany().HasForeignKey(x => x.RoutingId).OnDelete(DeleteBehavior.Restrict);

        // 并发控制：两个工位同时从同一张工单生成 SN 时，后保存的一方会失败，计划数量不会被超发
        // PostgreSQL 用系统列 xmin 作为行版本
        b.Property<uint>("Version").IsRowVersion();
    }
}
