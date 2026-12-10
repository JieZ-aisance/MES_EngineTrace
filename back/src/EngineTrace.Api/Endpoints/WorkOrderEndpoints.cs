using EngineTrace.Application.WorkOrders.GetWorkOrders;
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
                // Location 指向工单进度查询（按工单号，现场和 ERP 都只认工单号）
                return Results.Created($"/work-orders/{Uri.EscapeDataString(command.OrderNumber.Trim())}", new ImportWorkOrderResponse(id));
            })
            .WithName("ImportWorkOrder")
            .Produces<ImportWorkOrderResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // MES → ERP 回报：工单进度（已生成 SN、生产中、挂起、报废、完工数量）
        group.MapGet("/", async (GetWorkOrdersHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(new GetWorkOrdersQuery(), ct)))
            .WithName("GetWorkOrders")
            .Produces<IReadOnlyList<WorkOrderProgressDto>>();

        group.MapGet("/{orderNumber}", async (string orderNumber, GetWorkOrdersHandler handler, CancellationToken ct) =>
                Results.Ok((await handler.HandleAsync(new GetWorkOrdersQuery(orderNumber), ct)).Single()))
            .WithName("GetWorkOrder")
            .Produces<WorkOrderProgressDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    public record ImportWorkOrderResponse(Guid Id);
}
