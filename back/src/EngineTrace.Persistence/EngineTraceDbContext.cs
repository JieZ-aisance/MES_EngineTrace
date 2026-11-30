using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EngineTrace.Persistence;

public class EngineTraceDbContext : DbContext
{
    public EngineTraceDbContext(DbContextOptions<EngineTraceDbContext> options) : base(options) { }

    // 只为聚合根开 DbSet：OperationRecord、ProcessParameter 只能随 EngineBlock 一起读写
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<Routing> Routings => Set<Routing>();
    public DbSet<EngineBlock> EngineBlocks => Set<EngineBlock>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 读取本程序集 Configurations 文件夹里的全部 IEntityTypeConfiguration
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EngineTraceDbContext).Assembly);

        // Id 由 Entity 构造函数在内存里生成（Guid.NewGuid），数据库不生成
        // 不设置的话，EF 会把"已有 Id 的新子对象"误当成已存在的行去 UPDATE
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // 枚举存成字符串（"OnHold" 而不是 1）：直接查数据库也看得懂，枚举调整顺序也不会把旧数据弄错
        EnumAsString<EngineBlockStatus>(builder);
        EnumAsString<EmployeeRole>(builder);
        EnumAsString<EquipmentType>(builder);
        EnumAsString<ParameterType>(builder);
        EnumAsString<InspectionResult>(builder);
        EnumAsString<RecordingMode>(builder);

        // PostgreSQL 的 timestamptz 只接受 UTC；领域层可能传入 +01:00 这类本地时间，存之前统一转 UTC
        builder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
    }

    private static void EnumAsString<TEnum>(ModelConfigurationBuilder builder) where TEnum : struct, Enum =>
        builder.Properties<TEnum>().HaveConversion<string>().HaveMaxLength(30);

    private sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        v => v.ToUniversalTime(),
        v => v);
}
