using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Persistence.Tests;

// 连接真实的 PostgreSQL：整个测试运行开始时删库重建一次，保证表结构和迁移一致
// 默认连 docker compose 起的 PostgreSQL（用户名密码见仓库根目录 .env.example）
// 用的是单独的 engintrace_test 库，不会碰开发库；可用环境变量 ENGINTRACE_TEST_CONNECTION 覆盖
public sealed class DatabaseFixture : IDisposable
{
    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("ENGINTRACE_TEST_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=engintrace_test;Username=engintrace;Password=engintrace_dev";

    public DatabaseFixture()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
        db.Database.Migrate();   // 用迁移建表，而不是 EnsureCreated：顺便验证迁移本身是对的
    }

    // 每次调用都是一个新的 DbContext，模拟"另一个请求"：读到的一定是数据库里的数据，不是内存缓存
    public EngineTraceDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EngineTraceDbContext>();
        DependencyInjection.Configure(options, ConnectionString);
        return new EngineTraceDbContext(options.Options);
    }

    public void Dispose() { }
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
