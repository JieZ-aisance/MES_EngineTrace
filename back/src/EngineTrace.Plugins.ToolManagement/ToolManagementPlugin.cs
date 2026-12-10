using EngineTrace.Plugins.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EngineTrace.Plugins.ToolManagement;

// 刀具管理插件：
//   1. 每台加工设备上装的刀具都有寿命（可加工次数）
//   2. 开工前检查：这台设备上有刀具寿命到了，不许开工（IOperationStartGuard → 422）
//   3. 完工后计数：设备上每把刀的使用次数 +1，并记录这块缸体用了哪些刀（IOperationCompletedObserver）
//   4. 换刀：使用次数清零，记录谁换的
//   5. 追溯：一块缸体用过哪些刀；一把刀加工过哪些缸体（刀具出问题时找出受影响的缸体）
//
// 数据放在同一个数据库的独立 schema（tool_management）里，自己建表，不碰 MES 的表
public sealed class ToolManagementPlugin : IEngineTracePlugin
{
    public string Name => "刀具管理";
    public string RouteName => "tool-management";

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("EngineTrace")
            ?? throw new InvalidOperationException("刀具管理插件：缺少连接字符串 ConnectionStrings:EngineTrace");

        // 插件自己的数据源，不用 MES 的 DbContext
        services.AddSingleton(new ToolStore(NpgsqlDataSource.Create(connectionString)));
        services.AddSingleton<IOperationStartGuard, ToolLifeGuard>();
        services.AddSingleton<IOperationCompletedObserver, ToolUsageRecorder>();
    }

    public async Task InitializeAsync(IServiceProvider services, CancellationToken ct)
    {
        var store = services.GetRequiredService<ToolStore>();
        await store.EnsureSchemaAsync(ct);
        await store.SeedDemoToolsAsync(ct);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ToolEndpoints.Map(endpoints);
}

// 开工检查：设备上任何一把刀寿命到了，就拒绝开工
internal sealed class ToolLifeGuard(ToolStore store) : IOperationStartGuard
{
    public async Task CheckAsync(OperationStartContext context, CancellationToken ct)
    {
        var worn = await store.GetWornOutToolsAsync(context.EquipmentCode, ct);
        if (worn.Count == 0)
            return;

        var list = string.Join("、", worn.Select(t => $"{t.ToolCode}（{t.UsedCount}/{t.LifeLimit}）"));
        throw new PluginRejectionException("刀具管理",
            $"设备 {context.EquipmentCode} 上的刀具寿命已到：{list}，请先换刀再开工");
    }
}

// 完工计数：只算真正加工完的（OK 和 NG 都算，NG 件同样用了刀）
internal sealed class ToolUsageRecorder(ToolStore store) : IOperationCompletedObserver
{
    public Task OnCompletedAsync(OperationCompletedContext context, CancellationToken ct) =>
        store.RecordUsageAsync(context.EquipmentCode, context.SerialNumber, context.OperationCode, context.EndedAt, ct);
}
