using EngineTrace.Application.Reports.GetProductionSummary;

namespace EngineTrace.Api.Endpoints;

// 报表接口：只读，给前端首页和 AI 生产报告（MCP）用
public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reports").WithTags("Reports");

        // 生产概览：产量、合格率、各工序 NG 率、最常 NG 的参数
        // ?from=2026-12-10T00:00:00%2B01:00&to=...：统计区间 [from, to)，都不传表示全部历史
        group.MapGet("/production",
                async (DateTimeOffset? from, DateTimeOffset? to, GetProductionSummaryHandler handler, CancellationToken ct) =>
                    Results.Ok(await handler.HandleAsync(new GetProductionSummaryQuery(from, to), ct)))
            .WithName("GetProductionSummary")
            .Produces<ProductionSummaryDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
