using EngineTrace.Application.EngineBlocks.CompleteOperation;
using EngineTrace.Application.EngineBlocks.CreateEngineBlock;
using EngineTrace.Application.EngineBlocks.GetEngineBlocks;
using EngineTrace.Application.EngineBlocks.GetEngineBlockTrace;
using EngineTrace.Application.EngineBlocks.ReleaseEngineBlock;
using EngineTrace.Application.EngineBlocks.ScrapEngineBlock;
using EngineTrace.Application.EngineBlocks.StartOperation;
using EngineTrace.Application.Reports.GetProductionSummary;
using EngineTrace.Application.Routings.CreateRoutingVersion;
using EngineTrace.Application.Routings.GetRoutings;
using EngineTrace.Application.WorkOrders.GetWorkOrders;
using EngineTrace.Application.WorkOrders.ImportWorkOrder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EngineTrace.Application;

public static class DependencyInjection
{
    // Api 层在 Program.cs 里调用：builder.Services.AddApplication()
    // Scoped：和 DbContext 生命周期一致，一个 HTTP 请求一个实例
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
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
        services.AddScoped<CreateRoutingVersionHandler>();

        // 只读查询：前端页面、MES → ERP 回报、AI 生产报告共用
        services.AddScoped<GetEngineBlocksHandler>();
        services.AddScoped<GetWorkOrdersHandler>();
        services.AddScoped<GetProductionSummaryHandler>();
        services.AddScoped<GetRoutingsHandler>();
        return services;
    }
}

