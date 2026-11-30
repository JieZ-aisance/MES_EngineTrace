using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EngineTrace.Persistence;

public static class DependencyInjection
{
    // Api 层在 Program.cs 里调用：builder.Services.AddPersistence(connectionString)
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<EngineTraceDbContext>(options => Configure(options, connectionString));
        return services;
    }

    // 运行时和测试共用同一套配置，保证测试连的数据库结构和正式环境一致
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();   // EngineBlock → engine_blocks，SerialNumber → serial_number
}
