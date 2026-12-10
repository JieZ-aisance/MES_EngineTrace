using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EngineTrace.Web.Services;

// 前端调用 MES API 的唯一入口。前端和设备模拟器、.http 文件一样，只是 API 的一个使用者：
// 不引用 Application，业务规则都在后端，这里只做 HTTP ↔ 页面数据的转换
public sealed class MesApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ProductionSummary> GetProductionSummaryAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (from is not null) query.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to is not null) query.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");
        var url = "/reports/production" + (query.Count > 0 ? "?" + string.Join("&", query) : "");

        return (await http.GetFromJsonAsync<ProductionSummary>(url, Json, ct))!;
    }

    public async Task<IReadOnlyList<WorkOrderProgress>> GetWorkOrdersAsync(CancellationToken ct = default) =>
        (await http.GetFromJsonAsync<List<WorkOrderProgress>>("/work-orders", Json, ct))!;

    public Task<CommandResult> ImportWorkOrderAsync(
        string orderNumber, string productModel, int plannedQuantity, string routingCode, CancellationToken ct = default) =>
        PostAsync("/work-orders", new { orderNumber, productModel, plannedQuantity, routingCode }, ct);

    public async Task<IReadOnlyList<EngineBlockSummary>> GetEngineBlocksAsync(
        string? status, string? workOrderNumber, int take, CancellationToken ct = default)
    {
        var query = new List<string> { $"take={take}" };
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(workOrderNumber)) query.Add($"workOrderNumber={Uri.EscapeDataString(workOrderNumber.Trim())}");

        return (await http.GetFromJsonAsync<List<EngineBlockSummary>>("/engine-blocks?" + string.Join("&", query), Json, ct))!;
    }

    // 查不到返回 null（页面显示"没有这个 SN"）
    public async Task<EngineBlockTrace?> GetTraceAsync(string serialNumber, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/engine-blocks/{Uri.EscapeDataString(serialNumber.Trim())}/trace", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EngineBlockTrace>(Json, ct);
    }

    public Task<CommandResult> ScrapAsync(string serialNumber, string employeeNumber, CancellationToken ct = default) =>
        PostAsync($"/engine-blocks/{Uri.EscapeDataString(serialNumber)}/scrap", new { employeeNumber }, ct);

    public async Task<IReadOnlyList<RoutingSummary>> GetRoutingsAsync(CancellationToken ct = default) =>
        (await http.GetFromJsonAsync<List<RoutingSummary>>("/routings", Json, ct))!;

    // 查不到返回 null
    public async Task<RoutingDetail?> GetRoutingAsync(string code, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/routings/{Uri.EscapeDataString(code)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RoutingDetail>(Json, ct);
    }

    // 按新的工序顺序发新版本；顺序是否合法由 MES 判断（422 时返回原因）
    public Task<CommandResult> CreateRoutingVersionAsync(
        string sourceCode, string newCode, string? newName, IReadOnlyList<string> operationOrder, CancellationToken ct = default) =>
        PostAsync($"/routings/{Uri.EscapeDataString(sourceCode)}/versions", new { newCode, newName, operationOrder }, ct);

    // ---- 刀具管理插件：接口在 /plugins/tool-management 下；插件没装时返回 null ----

    private const string Tools = "/plugins/tool-management";

    public async Task<IReadOnlyList<ToolInfo>?> GetToolsAsync(string? equipmentCode = null, CancellationToken ct = default)
    {
        var url = $"{Tools}/tools" + (string.IsNullOrWhiteSpace(equipmentCode) ? "" : $"?equipmentCode={Uri.EscapeDataString(equipmentCode.Trim())}");
        return await GetPluginAsync<List<ToolInfo>>(url, ct);
    }

    public async Task<IReadOnlyList<ToolUsage>?> GetToolUsagesBySerialNumberAsync(string serialNumber, CancellationToken ct = default) =>
        await GetPluginAsync<List<ToolUsage>>($"{Tools}/engine-blocks/{Uri.EscapeDataString(serialNumber)}/tools", ct);

    public async Task<IReadOnlyList<ToolUsage>?> GetToolUsagesByToolAsync(string toolCode, CancellationToken ct = default) =>
        await GetPluginAsync<List<ToolUsage>>($"{Tools}/tools/{Uri.EscapeDataString(toolCode)}/engine-blocks", ct);

    public async Task<IReadOnlyList<ToolChange>?> GetToolChangesAsync(string toolCode, CancellationToken ct = default) =>
        await GetPluginAsync<List<ToolChange>>($"{Tools}/tools/{Uri.EscapeDataString(toolCode)}/changes", ct);

    public Task<CommandResult> ChangeToolAsync(string toolCode, string employeeNumber, CancellationToken ct = default) =>
        PostAsync($"{Tools}/tools/{Uri.EscapeDataString(toolCode)}/change", new { employeeNumber }, ct);

    public Task<CommandResult> AddToolAsync(
        string toolCode, string equipmentCode, string description, int lifeLimit, CancellationToken ct = default) =>
        PostAsync($"{Tools}/tools", new { toolCode, equipmentCode, description, lifeLimit }, ct);

    // 插件接口：404 表示插件没装（整个 /plugins/tool-management 不存在），返回 null
    private async Task<T?> GetPluginAsync<T>(string url, CancellationToken ct) where T : class
    {
        using var response = await http.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    // 写操作：成功返回 Ok；MES 拒绝（400 / 404 / 409 / 422）时返回 ProblemDetails 里的原因，页面直接显示给用户
    private async Task<CommandResult> PostAsync(string url, object body, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(url, body, Json, ct);
        if (response.IsSuccessStatusCode)
            return CommandResult.Ok;

        var problem = await TryReadProblemAsync(response, ct);
        return new CommandResult(false, problem ?? $"{(int)response.StatusCode} {response.ReasonPhrase}");
    }

    private static async Task<string?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return doc.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
