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

    // 并发以聚合为单位：缸体聚合里任何一处有改动（新工序记录、完工信息、新参数），缸体这一行都要一起 UPDATE
    //
    // EF 只对自己要 UPDATE / DELETE 的那一行检查并发令牌（xmin）。完工结果为 OK 时，被改的只有 operation_records、
    // 新插入的只有 process_parameters，缸体自己的列没变，EF 就不会 UPDATE engine_blocks，xmin 也就不会被检查：
    // 同一道工序同时到达的两个完工请求会都成功，参数被写两遍，甚至出现"工序 OK、缸体却已挂起"的矛盾数据
    //
    // 这里把缸体的 Status 标记为已修改（值不变），EF 就会执行
    //   UPDATE engine_blocks SET status = ... WHERE id = @id AND xmin = @读取时的版本
    // 后保存的请求因为 xmin 已经变了而更新 0 行 → DbUpdateConcurrencyException，整个事务回滚，Handler 转成 409
    //
    // SaveChanges() 和 SaveChangesAsync(ct) 内部都会调用下面这两个带 bool 参数的版本，所以只需要重写这两个
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchChangedEngineBlocks();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        TouchChangedEngineBlocks();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void TouchChangedEngineBlocks()
    {
        // 先让 EF 发现刚加进集合的子对象（如 StartOperation 里的 _operations.Add），否则它们还不是 Added 状态
        ChangeTracker.DetectChanges();

        // 只看没有改动的缸体：已经是 Modified 的（如 NG 挂起改了 Status）本来就会 UPDATE；新建的缸体还没有工序记录
        foreach (var block in ChangeTracker.Entries<EngineBlock>().Where(e => e.State == EntityState.Unchanged))
        {
            var childChanged = block.Entity.Operations.Any(o => IsChanged(o) || o.Parameters.Any(IsChanged));
            if (childChanged)
                block.Property(b => b.Status).IsModified = true;
        }
    }

    private bool IsChanged(object entity) =>
        Entry(entity).State is EntityState.Added or EntityState.Modified or EntityState.Deleted;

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
