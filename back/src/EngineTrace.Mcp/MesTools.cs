using System.ComponentModel;
using System.Net;
using ModelContextProtocol.Server;

namespace EngineTrace.Mcp;

// 给 AI 用的工具：每个工具对应一个 MES 只读接口，直接返回接口的 JSON，由 AI 自己理解和总结
// 描述写清楚字段含义和口径，AI 才不会算错（如合格率的定义、时间区间是左闭右开）
[McpServerToolType]
public sealed class MesTools(HttpClient http)
{
    [McpServerTool(Name = "get_production_summary", ReadOnly = true, OpenWorld = false)]
    [Description("""
        读取 HR10 缸体机加工线的生产概览。返回 JSON：
        - current：当前全部缸体按状态的数量（total、inProduction 生产中、onHold 挂起待处置、scrapped 报废、readyForAssembly 可交付装配），不受时间区间影响
        - period：区间内的产出。started 投入（第一道工序开工）、completed 完工下线（已放行）、scrapped 报废、yieldRate 合格率 = completed / (completed + scrapped)，0–1 的小数
        - operations：各工序（OP10–OP180，按路线顺序）区间内的完工次数 completed、NG 次数 ng、NG 率 ngRate（0–1）
        - topNgParameters：区间内 NG 次数最多的检验项（工序、参数名、类型、次数），用于分析故障原因
        时间区间 [from, to)，都不传表示全部历史。
        """)]
    public Task<string> GetProductionSummary(
        [Description("区间开始，ISO 8601 带时区，如 2026-12-11T00:00:00+01:00；不传表示不限")] string? from = null,
        [Description("区间结束（不含），ISO 8601 带时区；不传表示不限")] string? to = null,
        CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(from)) query.Add($"from={Uri.EscapeDataString(from)}");
        if (!string.IsNullOrWhiteSpace(to)) query.Add($"to={Uri.EscapeDataString(to)}");
        return GetAsync("/reports/production" + (query.Count > 0 ? "?" + string.Join("&", query) : ""), ct);
    }

    [McpServerTool(Name = "list_work_orders", ReadOnly = true, OpenWorld = false)]
    [Description("""
        列出全部工单和进度（MES 回报 ERP 的内容）。每张工单：orderNumber 工单号、productModel 型号、routingCode 工艺路线、
        plannedQuantity 计划数量、releasedQuantity 已生成 SN 数、remainingQuantity 剩余名额，
        以及按缸体当前状态统计的 inProduction 生产中、onHold 挂起、scrapped 报废、completed 完工（已放行）。
        """)]
    public Task<string> ListWorkOrders(CancellationToken ct = default) => GetAsync("/work-orders", ct);

    [McpServerTool(Name = "list_engine_blocks", ReadOnly = true, OpenWorld = false)]
    [Description("""
        列出缸体概要，最近有动作的在前。可按状态或工单筛选，例如 status=OnHold 查挂起待质检员处置的缸体。
        每行：serialNumber SN、status 状态、workOrderNumber 工单、completedOperations 已完工工序数、
        lastOperationCode / lastOperationResult 最近一道工序及结果、lastActivityAt 最近动作时间。
        """)]
    public Task<string> ListEngineBlocks(
        [Description("状态：InProduction 生产中、OnHold 挂起、Scrapped 报废、ReadyForAssembly 可交付装配；不传表示全部")] string? status = null,
        [Description("工单号；不传表示全部")] string? workOrderNumber = null,
        [Description("最多返回多少条，默认 50，上限 500")] int take = 50,
        CancellationToken ct = default)
    {
        var query = new List<string> { $"take={take}" };
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(workOrderNumber)) query.Add($"workOrderNumber={Uri.EscapeDataString(workOrderNumber)}");
        return GetAsync("/engine-blocks?" + string.Join("&", query), ct);
    }

    [McpServerTool(Name = "get_engine_block_trace", ReadOnly = true, OpenWorld = false)]
    [Description("""
        按 SN 查询一块缸体的完整履历：状态、工单、毛坯批次、料架号、报废判定人；
        以及每道工序的设备、人员、开工 / 完工时间、结果，和每个参数的值、单位、上下限、判定结果（NG 的就是超差项）。
        用于追溯某块缸体为什么挂起或报废。
        """)]
    public Task<string> GetEngineBlockTrace(
        [Description("缸体 SN，如 SN-001")] string serialNumber,
        CancellationToken ct = default) =>
        GetAsync($"/engine-blocks/{Uri.EscapeDataString(serialNumber.Trim())}/trace", ct);

    // 成功时原样返回 JSON；失败时返回一句说明（AI 能读懂），不抛异常打断对话
    private async Task<string> GetAsync(string url, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync(url, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => body,
                HttpStatusCode.NotFound => $"MES 返回 404：找不到对象。{body}",
                _ => $"MES 返回 {(int)response.StatusCode}：{body}",
            };
        }
        catch (HttpRequestException ex)
        {
            return $"连不上 MES API（{http.BaseAddress}）：{ex.Message}。请确认 EngineTrace.Api 已启动。";
        }
    }
}
