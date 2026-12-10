using EngineTrace.Application.EngineBlocks.CompleteOperation;
using EngineTrace.Application.EngineBlocks.CreateEngineBlock;
using EngineTrace.Application.EngineBlocks.StartOperation;
using EngineTrace.Domain;

namespace EngineTrace.Api.Endpoints;

// 缸体相关的接口：每个接口只做"HTTP ↔ 用例"的转换，不写业务逻辑
// 异常不在这里捕获，统一交给 ExceptionHandling 转成 HTTP 状态码
public static class EngineBlockEndpoints
{
    public static IEndpointRouteBuilder MapEngineBlockEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/engine-blocks").WithTags("EngineBlocks");

        // F2：OP10 生成 SN，绑定毛坯批次
        group.MapPost("/", async (CreateEngineBlockCommand command, CreateEngineBlockHandler handler, CancellationToken ct) =>
            {
                var id = await handler.HandleAsync(command, ct);
                return Results.Created($"/engine-blocks/{id}", new CreateEngineBlockResponse(id));
            })
            .WithName("CreateEngineBlock")
            .Produces<CreateEngineBlockResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // F3：开工（设备扫码后请求互锁）。SN 和工序编号在路径里，其余在请求体里
        // 200 = 允许开工；422 = 不允许（挂起件、跳序、已做过等），设备据此拒绝加工
        group.MapPost("/{serialNumber}/operations/{operationCode}/start",
                async (string serialNumber, string operationCode, StartOperationRequest request,
                       StartOperationHandler handler, CancellationToken ct) =>
                {
                    var command = new StartOperationCommand(
                        serialNumber, operationCode, request.EquipmentCode, request.EmployeeNumber, request.StartedAt);
                    var id = await handler.HandleAsync(command, ct);
                    return Results.Ok(new StartOperationResponse(id));
                })
            .WithName("StartOperation")
            .Produces<StartOperationResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // F4 + F5 + F6：完工，上报参数；MES 判定 OK / NG，NG 自动挂起
        // 200 = 已记录，响应里带工序结果和缸体状态（OnHold 时设备应把缸体下线）
        // 422 = 不接受（没在做这道工序、漏报测量值、挂起件等）
        group.MapPost("/{serialNumber}/operations/{operationCode}/complete",
                async (string serialNumber, string operationCode, CompleteOperationRequest request,
                       CompleteOperationHandler handler, CancellationToken ct) =>
                {
                    var command = new CompleteOperationCommand(
                        serialNumber, operationCode, request.EndedAt, request.Parameters, request.ManualResult);
                    return Results.Ok(await handler.HandleAsync(command, ct));
                })
            .WithName("CompleteOperation")
            .Produces<CompleteOperationResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return app;
    }

    public record CreateEngineBlockResponse(Guid Id);

    // 请求体只放路径里没有的字段；Api 层把"路径 + 请求体"拼成 Application 层的 Command
    public record StartOperationRequest(string EquipmentCode, string EmployeeNumber, DateTimeOffset? StartedAt);

    public record StartOperationResponse(Guid OperationRecordId);

    public record CompleteOperationRequest(
        DateTimeOffset? EndedAt,
        IReadOnlyList<ParameterInput>? Parameters,
        InspectionResult? ManualResult);
}
