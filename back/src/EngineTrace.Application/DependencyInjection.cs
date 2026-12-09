using EngineTrace.Application.EngineBlocks.CreateEngineBlock;
using Microsoft.Extensions.DependencyInjection;

namespace EngineTrace.Application;

public static class DependencyInjection
{
    // Api 层在 Program.cs 里调用：builder.Services.AddApplication()
    // Scoped：和 DbContext 生命周期一致，一个 HTTP 请求一个实例
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateEngineBlockHandler>();
        return services;
    }
}
