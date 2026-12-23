using EngineTrace.Application.WorkOrders.ImportWorkOrder;

namespace EngineTrace.Api.Endpoints;

// 工单相关的接口：每个接口只做"HTTP ↔ 用例"的转换，不写业务逻辑
public static class WorkOrderEndpoints
{
    public static IEndpointRouteBuilder MapWorkOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/work-orders").WithTags("WorkOrders");

        // F1：接收工单（模拟 ERP 下达）
        // 201 = 已创建；404 = 路线编号不存在；409 = 工单号已存在；400 = 计划数量 ≤ 0 等
        group.MapPost("/", async (ImportWorkOrderCommand command, ImportWorkOrderHandler handler, CancellationToken ct) =>
            {
                var id = await handler.HandleAsync(command, ct);
                // Phase 1 没有查询工单的接口，不返回 Location 头，免得指向一个不存在的地址
                return Results.Created((string?)null, new ImportWorkOrderResponse(id));
            })
            .WithName("ImportWorkOrder")
            .Produces<ImportWorkOrderResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    public record ImportWorkOrderResponse(Guid Id);
}
