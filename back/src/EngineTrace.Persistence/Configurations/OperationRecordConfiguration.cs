using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class OperationRecordConfiguration : IEntityTypeConfiguration<OperationRecord>
{
    public void Configure(EntityTypeBuilder<OperationRecord> b)
    {
        b.ToTable("operation_records");

        b.Property(x => x.OperationCode).HasMaxLength(RoutingOperation.OperationCodeMaxLength);
        b.Property(x => x.RecordingMode);
        b.Property(x => x.Result);

        // Phase 1 不支持返修：同一块缸体的同一道工序只有一条记录，和领域规则一致
        b.HasIndex("EngineBlockId", nameof(OperationRecord.OperationCode)).IsUnique();

        b.HasOne<Equipment>().WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Parameters)
            .WithOne()
            .HasForeignKey("OperationRecordId")
            .IsRequired() 
            .OnDelete(DeleteBehavior.Cascade);

        b.Navigation(x => x.Parameters)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
