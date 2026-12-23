using EngineTrace.Application.EngineBlocks.CompleteOperation;
using EngineTrace.Application.EngineBlocks.CreateEngineBlock;
using EngineTrace.Application.EngineBlocks.GetEngineBlockTrace;
using EngineTrace.Application.EngineBlocks.ReleaseEngineBlock;
using EngineTrace.Application.EngineBlocks.ScrapEngineBlock;
using EngineTrace.Application.EngineBlocks.StartOperation;
using EngineTrace.Application.WorkOrders.ImportWorkOrder;
using EngineTrace.Persistence;
using EngineTrace.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EngineTrace.Application;

public static class DependencyInjection
{
    // Api 层在 Program.cs 里调用：builder.Services.AddApplication(connectionString)
    // 由这里注册 Persistence：Api 只引用 Application，不直接接触数据库相关的类型
    // Scoped：和 DbContext 生命周期一致，一个 HTTP 请求一个实例
    public static IServiceCollection AddApplication(this IServiceCollection services, string connectionString)
    {
        services.AddPersistence(connectionString);

        // 当前时间的来源：运行时用系统时钟；测试时可以替换成固定时间
        // TryAdd：如果调用方已经注册了（比如测试），就不覆盖
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<CreateEngineBlockHandler>();
        services.AddScoped<StartOperationHandler>();
        services.AddScoped<CompleteOperationHandler>();
        services.AddScoped<ReleaseEngineBlockHandler>();
        services.AddScoped<ScrapEngineBlockHandler>();
        services.AddScoped<GetEngineBlockTraceHandler>();
        services.AddScoped<ImportWorkOrderHandler>();
        return services;
    }

    // 开发环境启动时调用：自动执行迁移建表，再写入种子数据（已有数据则跳过）
    // 放在 Application 而不是 Program.cs：Api 不需要知道 DbContext、迁移和种子数据
    public static async Task InitializeDevDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EngineTraceDbContext>();
        await db.Database.MigrateAsync();
        await DevDataSeeder.SeedAsync(db);
    }
}

