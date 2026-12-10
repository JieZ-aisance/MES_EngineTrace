using EngineTrace.Application.Routings.CreateRoutingVersion;
using EngineTrace.Application.Routings.GetRoutings;

namespace EngineTrace.Api.Endpoints;

// 工艺路线（MES 工艺主数据）：查询，以及按新工序顺序发新版本
public static class RoutingEndpoints
{
    public static IEndpointRouteBuilder MapRoutingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/routings").WithTags("Routings");

        group.MapGet("/", async (GetRoutingsHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.ListAsync(ct)))
            .WithName("GetRoutings")
            .Produces<IReadOnlyList<RoutingSummaryDto>>();

        group.MapGet("/{code}", async (string code, GetRoutingsHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.GetAsync(code, ct)))
            .WithName("GetRouting")
            .Produces<RoutingDetailDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // 发新版本：原路线不变（R17）
        // 201 = 已创建；404 = 原路线不存在；409 = 新编号已存在；422 = 顺序不合法（缺工序、动了首末工序、没变化）
        group.MapPost("/{code}/versions", async (
                string code, CreateRoutingVersionRequest request, CreateRoutingVersionHandler handler, CancellationToken ct) =>
            {
                var newCode = await handler.HandleAsync(
                    new CreateRoutingVersionCommand(code, request.NewCode, request.NewName, request.OperationOrder), ct);
                return Results.Created($"/routings/{Uri.EscapeDataString(newCode)}", new { code = newCode });
            })
            .WithName("CreateRoutingVersion")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return app;
    }

    // 原路线编号在 URL 里，请求体只放新版本的内容
    public record CreateRoutingVersionRequest(string NewCode, string? NewName, IReadOnlyList<string> OperationOrder);
}
