using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EngineTrace.Plugins.ToolManagement;

// 插件接口，主程序把它们挂在 /plugins/tool-management 下面
internal static class ToolEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        // 刀具列表，可按设备筛选：GET /plugins/tool-management/tools?equipmentCode=MC-120
        group.MapGet("/tools", async (string? equipmentCode, ToolStore store, CancellationToken ct) =>
            Results.Ok((await store.GetToolsAsync(Blank(equipmentCode), ct)).Select(ToDto)));

        // 新装一把刀
        group.MapPost("/tools", async (AddToolRequest request, ToolStore store, TimeProvider time, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.ToolCode) || string.IsNullOrWhiteSpace(request.EquipmentCode))
                return Problem(StatusCodes.Status400BadRequest, "刀号和设备编号不能为空");
            if (request.LifeLimit <= 0)
                return Problem(StatusCodes.Status400BadRequest, "寿命必须大于 0");

            var added = await store.AddToolAsync(request.ToolCode.Trim(), request.EquipmentCode.Trim(),
                request.Description?.Trim() ?? "", request.LifeLimit, time.GetUtcNow(), ct);
            return added
                ? Results.Created($"/plugins/tool-management/tools/{request.ToolCode.Trim()}", null)
                : Problem(StatusCodes.Status409Conflict, $"刀号 {request.ToolCode.Trim()} 已存在");
        });

        // 换刀：使用次数清零
        group.MapPost("/tools/{toolCode}/change", async (
            string toolCode, ChangeToolRequest request, ToolStore store, TimeProvider time, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.EmployeeNumber))
                return Problem(StatusCodes.Status400BadRequest, "换刀人工号不能为空");

            var tool = await store.ChangeToolAsync(toolCode, request.EmployeeNumber.Trim(), time.GetUtcNow(), ct);
            return tool is null
                ? Problem(StatusCodes.Status404NotFound, $"刀具 {toolCode} 不存在")
                : Results.Ok(ToDto(tool));
        });

        // 换刀记录
        group.MapGet("/tools/{toolCode}/changes", async (string toolCode, ToolStore store, CancellationToken ct) =>
            Results.Ok(await store.GetChangesAsync(toolCode, ct)));

        // 反查：这把刀加工过哪些缸体（刀具崩刃时找出要复检的缸体）
        group.MapGet("/tools/{toolCode}/engine-blocks", async (string toolCode, ToolStore store, CancellationToken ct) =>
            Results.Ok(await store.GetUsagesByToolAsync(toolCode, ct)));

        // 追溯：这块缸体用过哪些刀
        group.MapGet("/engine-blocks/{serialNumber}/tools", async (string serialNumber, ToolStore store, CancellationToken ct) =>
            Results.Ok(await store.GetUsagesBySerialNumberAsync(serialNumber, ct)));
    }

    private static object ToDto(Tool t) => new
    {
        t.ToolCode,
        t.EquipmentCode,
        t.Description,
        t.LifeLimit,
        t.UsedCount,
        t.Remaining,
        t.WornOut,
        t.InstalledAt,
    };

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static IResult Problem(int status, string detail) => Results.Problem(statusCode: status, detail: detail);

    private sealed record AddToolRequest(string ToolCode, string EquipmentCode, string? Description, int LifeLimit);

    private sealed record ChangeToolRequest(string EmployeeNumber);
}
