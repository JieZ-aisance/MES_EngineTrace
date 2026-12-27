using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EngineTrace.Web.Models;

namespace EngineTrace.Web.Services;

// 调用后端 API 的唯一入口：页面不直接用 HttpClient，URL 拼接、JSON 设置、错误转换都集中在这里
public sealed class EngineTraceApi(HttpClient http)
{
    // Web 默认设置：属性名用 camelCase，读取时不区分大小写
    // 枚举按名称读写，和后端的 JsonStringEnumConverter 一致
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // F9：按 SN 查询履历
    public async Task<EngineBlockTrace> GetTraceAsync(string serialNumber, CancellationToken ct = default)
    {
        // SN 放在 URL 路径里，特殊字符要转义（如空格、"/"）
        var sn = Uri.EscapeDataString(serialNumber.Trim());

        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync($"engine-blocks/{sn}/trace", ct);
        }
        catch (HttpRequestException)
        {
            // API 没启动、地址配错、网络不通，都会走到这里
            throw new ApiException(
                $"无法连接 API（{http.BaseAddress}）。请确认 API 已启动，且配置 Api:BaseUrl 的地址正确。");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // 超时也抛 OperationCanceledException；ct 没有被取消，说明不是页面主动放弃的，要告诉用户
            throw new ApiException($"API 在 {http.Timeout.TotalSeconds:0} 秒内没有响应，请稍后重试。");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
                return await ReadTraceAsync(response, ct);

            throw await ToApiExceptionAsync(response, ct);
        }
    }

    // 成功响应的反序列化也可能失败，要转成 ApiException，否则页面接不住，会进入 Blazor 的错误界面，loading 也不会复位
    // 最常见的原因：后端 DTO 加了字段类型变化或新的枚举值，前端 Models 里复制的那份没有同步
    private static async Task<EngineBlockTrace> ReadTraceAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<EngineBlockTrace>(Json, ct)
                ?? throw new ApiException("API 返回了空内容");
        }
        catch (JsonException ex)
        {
            // ex.Path 指出哪个字段出错，如 $.operations[0].result，方便对照后端 DTO
            throw new ApiException($"无法解析 API 返回的数据（{ex.Path}）：前端模型可能和后端 DTO 不一致，请更新前端。");
        }
        catch (NotSupportedException)
        {
            throw new ApiException("API 返回的不是 JSON（Content-Type 不对），请检查 API 地址配置。");
        }
        catch (HttpRequestException)
        {
            throw new ApiException("读取 API 响应时连接中断，请重试。");
        }
    }

    // 后端出错时返回 ProblemDetails（RFC 9457）：detail 是给人看的具体原因，如"缸体 SN-999 不存在"
    private static async Task<ApiException> ToApiExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        ProblemDetails? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, ct);
        }
        catch (JsonException)
        {
            // 不是 ProblemDetails 格式（如 500 的默认错误页），只用状态码
        }

        var message = problem?.Detail ?? problem?.Title ?? response.StatusCode switch
        {
            HttpStatusCode.NotFound => "找不到对象",
            HttpStatusCode.InternalServerError => "服务器内部错误",
            _ => $"请求失败（HTTP {(int)response.StatusCode}）"
        };

        return new ApiException(message, response.StatusCode);
    }

    private sealed record ProblemDetails(string? Title, string? Detail, int? Status);
}

// 页面只需要处理这一种异常：Message 可以直接显示给用户
public sealed class ApiException(string message, HttpStatusCode? statusCode = null) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}
