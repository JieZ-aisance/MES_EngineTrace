using EngineTrace.Application.EngineBlocks.CompleteOperation;
using EngineTrace.Application.EngineBlocks.CreateEngineBlock;
using EngineTrace.Application.EngineBlocks.GetEngineBlockTrace;
using EngineTrace.Application.EngineBlocks.ReleaseEngineBlock;
using EngineTrace.Application.EngineBlocks.ScrapEngineBlock;
using EngineTrace.Application.Contracts;
using EngineTrace.Application.EngineBlocks.StartOperation;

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
                // Location 指向能查到这块缸体的接口：按 SN 查追溯（领域层存 SN 时会去掉首尾空格）
                var sn = Uri.EscapeDataString(command.SerialNumber.Trim());
                return Results.Created($"/engine-blocks/{sn}/trace", new CreateEngineBlockResponse(id));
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

        // F8：OP180 放行，记录料架号。前提是 OP180 本身也已开工并合格完工
        // 204 = 已放行，状态变为 ReadyForAssembly；422 = 有工序未合格完成、缸体已挂起 / 报废 / 放行过
        group.MapPost("/{serialNumber}/release",
                async (string serialNumber, ReleaseEngineBlockRequest request,
                       ReleaseEngineBlockHandler handler, CancellationToken ct) =>
                {
                    await handler.HandleAsync(new ReleaseEngineBlockCommand(serialNumber, request.RackNumber), ct);
                    return Results.NoContent();
                })
            .WithName("ReleaseEngineBlock")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // F7：质检员处置挂起件，判定报废
        // 204 = 已报废；422 = 缸体不是挂起状态，或工号不是质检员
        group.MapPost("/{serialNumber}/scrap",
                async (string serialNumber, ScrapEngineBlockRequest request,
                       ScrapEngineBlockHandler handler, CancellationToken ct) =>
                {
                    var command = new ScrapEngineBlockCommand(serialNumber, request.EmployeeNumber);
                    await handler.HandleAsync(command, ct);
                    return Results.NoContent();
                })
            .WithName("ScrapEngineBlock")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // F9：按 SN 查询履历：每道工序的设备、人员、时间、参数、结果
        group.MapGet("/{serialNumber}/trace",
                async (string serialNumber, GetEngineBlockTraceHandler handler, CancellationToken ct) =>
                    Results.Ok(await handler.HandleAsync(new GetEngineBlockTraceQuery(serialNumber), ct)))
            .WithName("GetEngineBlockTrace")
            .Produces<EngineBlockTraceDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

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

    public record ReleaseEngineBlockRequest(string RackNumber);

    public record ScrapEngineBlockRequest(string EmployeeNumber);
}
