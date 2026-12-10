using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EngineTrace.Plugins.Abstractions;

// 插件入口：每个插件程序集里有且只有一个实现类（带公开无参构造函数）
// 主程序启动时扫描 plugins 目录，用独立的 AssemblyLoadContext 加载插件，按下面的顺序调用：
//   ConfigureServices（注册服务，包括钩子）→ 主程序 Build → InitializeAsync（建表、种数据）→ MapEndpoints
public interface IEngineTracePlugin
{
    // 插件名称，用于日志和接口路径（/plugins/{RouteName}）
    string Name { get; }

    // 接口路径里的一段，只用小写字母、数字和连字符，如 "tool-management"
    string RouteName { get; }

    // 注册插件自己的服务；要接入 MES 流程时注册 IOperationStartGuard / IOperationCompletedObserver
    // configuration 是主程序的配置，插件可以读连接字符串、读 Plugins:{Name} 下自己的配置
    void ConfigureServices(IServiceCollection services, IConfiguration configuration);

    // 启动时调用一次：建自己的表、写演示数据等
    Task InitializeAsync(IServiceProvider services, CancellationToken ct);

    // 插件自己的接口，统一挂在 /plugins/{RouteName} 下面，不会和 MES 的接口冲突
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
