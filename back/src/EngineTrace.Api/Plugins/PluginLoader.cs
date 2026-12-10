using System.Reflection;
using System.Runtime.Loader;
using EngineTrace.Plugins.Abstractions;

namespace EngineTrace.Api.Plugins;

// Phase 2 插件加载：扫描插件目录下的每个子目录，每个子目录是一个插件（dotnet publish 的输出）
//   plugins/
//     ToolManagement/
//       EngineTrace.Plugins.ToolManagement.dll   ← 主程序集：文件名和目录名对应
//       （插件自己的依赖）
// 每个插件用独立的 AssemblyLoadContext 加载：插件之间的依赖版本互不影响
// 主程序已经有的程序集（插件契约、ASP.NET Core、Npgsql…）交回默认上下文，用主程序那一份，类型才对得上
public static class PluginLoader
{
    public static IReadOnlyList<IEngineTracePlugin> Load(string directory, ILogger logger)
    {
        if (!Directory.Exists(directory))
        {
            logger.LogInformation("插件目录 {Directory} 不存在，不加载插件", directory);
            return [];
        }

        var plugins = new List<IEngineTracePlugin>();
        foreach (var pluginDir in Directory.GetDirectories(directory).Order())
        {
            var name = Path.GetFileName(pluginDir);
            var mainAssembly = Directory.GetFiles(pluginDir, $"*.{name}.dll").SingleOrDefault()
                               ?? Path.Combine(pluginDir, $"{name}.dll");
            if (!File.Exists(mainAssembly))
            {
                logger.LogWarning("插件目录 {Directory} 里找不到主程序集（*.{Name}.dll），跳过", pluginDir, name);
                continue;
            }

            var context = new PluginLoadContext(mainAssembly);
            var assembly = context.LoadFromAssemblyPath(mainAssembly);
            var types = assembly.GetTypes()
                .Where(t => typeof(IEngineTracePlugin).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false })
                .ToList();
            if (types.Count != 1)
                throw new InvalidOperationException($"插件 {mainAssembly} 里应该有且只有一个 IEngineTracePlugin 实现，实际 {types.Count} 个");

            var plugin = (IEngineTracePlugin)Activator.CreateInstance(types[0])!;
            logger.LogInformation("已加载插件 {Plugin}（{Assembly}）", plugin.Name, assembly.GetName());
            plugins.Add(plugin);
        }

        return plugins;
    }

    private sealed class PluginLoadContext(string mainAssemblyPath) : AssemblyLoadContext(isCollectible: false)
    {
        private readonly AssemblyDependencyResolver _resolver = new(mainAssemblyPath);

        protected override Assembly? Load(AssemblyName name)
        {
            // 主程序已经带了的程序集：交回默认上下文（返回 null），共用一份
            if (IsSharedWithHost(name))
                return null;

            var path = _resolver.ResolveAssemblyToPath(name);
            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
        }

        private static bool IsSharedWithHost(AssemblyName name)
        {
            try
            {
                Default.LoadFromAssemblyName(name);
                return true;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
        }
    }
}
