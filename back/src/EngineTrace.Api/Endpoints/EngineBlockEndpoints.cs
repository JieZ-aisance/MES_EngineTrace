using EngineTrace.Application.EngineBlocks.CreateEngineBlock;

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

        return app;
    }

    public record CreateEngineBlockResponse(Guid Id);
}
