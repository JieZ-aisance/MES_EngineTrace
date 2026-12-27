using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.Tests;

// Handler 的测试连真实的 PostgreSQL：用例的价值在于"加载 → 领域规则 → 保存"整条链路，用内存假库测不出映射和并发问题
// 用单独的 engintrace_app_test 库：dotnet test 会并行跑各个测试项目，不能和 Persistence 测试的库共用（它会删库重建）
// 可用环境变量 ENGINTRACE_APP_TEST_CONNECTION 覆盖
public sealed class DatabaseFixture : IDisposable
{
    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("ENGINTRACE_APP_TEST_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=engintrace_app_test;Username=engintrace;Password=engintrace_dev";

    public DatabaseFixture()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    // 每次调用都是一个新的 DbContext，模拟"另一个请求"
    public EngineTraceDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EngineTraceDbContext>();
        Persistence.DependencyInjection.Configure(options, ConnectionString);
        return new EngineTraceDbContext(options.Options);
    }

    public void Dispose() { }
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}

// 固定的"当前时间"：验证不传时间时 Handler 用的是 TimeProvider
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
