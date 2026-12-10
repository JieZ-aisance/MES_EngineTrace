using EngineTrace.Plugins.Abstractions;

namespace EngineTrace.Api.Plugins;

// Program.cs 里接入插件的三步：注册服务 → 初始化 → 映射接口
public static class PluginExtensions
{
    // 读配置 Plugins:Directory（默认是程序目录下的 plugins），加载插件并注册它们的服务
    public static IReadOnlyList<IEngineTracePlugin> AddPlugins(this WebApplicationBuilder builder)
    {
        var directory = builder.Configuration["Plugins:Directory"];
        directory = string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(AppContext.BaseDirectory, "plugins")
            : Path.GetFullPath(directory, builder.Environment.ContentRootPath);

        using var loggerFactory = LoggerFactory.Create(l => l.AddConsole());
        var plugins = PluginLoader.Load(directory, loggerFactory.CreateLogger("EngineTrace.Plugins"));

        foreach (var plugin in plugins)
            plugin.ConfigureServices(builder.Services, builder.Configuration);

        return plugins;
    }

    public static async Task InitializePluginsAsync(this WebApplication app, IReadOnlyList<IEngineTracePlugin> plugins)
    {
        foreach (var plugin in plugins)
        {
            using var scope = app.Services.CreateScope();
            await plugin.InitializeAsync(scope.ServiceProvider, app.Lifetime.ApplicationStopping);
        }
    }

    // 每个插件的接口挂在 /plugins/{RouteName} 下面；GET /plugins 列出已加载的插件
    public static void MapPlugins(this WebApplication app, IReadOnlyList<IEngineTracePlugin> plugins)
    {
        app.MapGet("/plugins", () => plugins.Select(p => new { p.Name, Route = $"/plugins/{p.RouteName}" }));

        foreach (var plugin in plugins)
            plugin.MapEndpoints(app.MapGroup($"/plugins/{plugin.RouteName}").WithTags(plugin.Name));
    }
}
