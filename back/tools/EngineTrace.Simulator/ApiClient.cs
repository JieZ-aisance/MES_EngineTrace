using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EngineTrace.Simulator;

// 模拟器眼里的 MES：只有 HTTP 接口。不引用任何后端项目，和真实设备一样只认接口契约
// 枚举一律当字符串处理（"OnHold"、"NG"），设备不需要知道 MES 内部的类型
public sealed class ApiClient(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<ApiResponse> ImportWorkOrderAsync(string orderNumber, int plannedQuantity, string routingCode) =>
        PostAsync("/work-orders", new { orderNumber, productModel = "HR10", plannedQuantity, routingCode });

    public Task<ApiResponse> CreateEngineBlockAsync(string workOrderNumber, string serialNumber, string castingBatchNumber) =>
        PostAsync("/engine-blocks", new { workOrderNumber, serialNumber, castingBatchNumber });

    public Task<ApiResponse> StartAsync(string sn, string op, string equipmentCode, string employeeNumber) =>
        PostAsync($"/engine-blocks/{Uri.EscapeDataString(sn)}/operations/{op}/start", new { equipmentCode, employeeNumber });

    public Task<ApiResponse> CompleteAsync(string sn, string op, IEnumerable<ReportedValue> values, string? manualResult = null) =>
        PostAsync($"/engine-blocks/{Uri.EscapeDataString(sn)}/operations/{op}/complete",
            new { parameters = values.Select(v => v.ToJson()).ToList(), manualResult });

    public Task<ApiResponse> ScrapAsync(string sn, string employeeNumber) =>
        PostAsync($"/engine-blocks/{Uri.EscapeDataString(sn)}/scrap", new { employeeNumber });

    public Task<ApiResponse> ReleaseAsync(string sn, string rackNumber) =>
        PostAsync($"/engine-blocks/{Uri.EscapeDataString(sn)}/release", new { rackNumber });

    public Task<ApiResponse> GetTraceAsync(string sn) =>
        GetAsync($"/engine-blocks/{Uri.EscapeDataString(sn)}/trace");

    public Task<ApiResponse> GetWorkOrderAsync(string orderNumber) =>
        GetAsync($"/work-orders/{Uri.EscapeDataString(orderNumber)}");

    // 刀具管理插件（Phase 2）：没装插件时返回 404
    public Task<ApiResponse> GetToolsAsync(string equipmentCode) =>
        GetAsync($"/plugins/tool-management/tools?equipmentCode={Uri.EscapeDataString(equipmentCode)}");

    public Task<ApiResponse> ChangeToolAsync(string toolCode, string employeeNumber) =>
        PostAsync($"/plugins/tool-management/tools/{Uri.EscapeDataString(toolCode)}/change", new { employeeNumber });

    private async Task<ApiResponse> PostAsync(string path, object body)
    {
        using var response = await http.PostAsJsonAsync(path, body, Json);
        return await ApiResponse.ReadAsync(response);
    }

    private async Task<ApiResponse> GetAsync(string path)
    {
        using var response = await http.GetAsync(path);
        return await ApiResponse.ReadAsync(response);
    }
}

// 一次调用的结果：状态码 + 响应体（JSON）。出错时 Detail 是 ProblemDetails 里的说明
public sealed record ApiResponse(int Status, JsonNode? Body)
{
    public bool IsSuccess => Status is >= 200 and < 300;

    public string? Detail => Body?["detail"]?.GetValue<string>();

    public string? this[string property] => Body?[property]?.ToString();

    public static async Task<ApiResponse> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        JsonNode? body = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            try { body = JsonNode.Parse(text); }
            catch (JsonException) { body = JsonValue.Create(text); }
        }
        return new ApiResponse((int)response.StatusCode, body);
    }

    public override string ToString() => IsSuccess ? $"{Status}" : $"{Status} {Detail}";
}

// 设备完工时上报的一个值：只有名称 + 数值或文本
public sealed record ReportedValue(string Name, decimal? Value = null, string? TextValue = null)
{
    public object ToJson() => TextValue is not null ? new { name = Name, textValue = TextValue } : new { name = Name, value = Value };
}
