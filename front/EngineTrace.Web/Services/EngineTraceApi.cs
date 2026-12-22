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
            // 在浏览器里，API 没启动、地址配错、CORS 不允许，都表现为同一个网络错误，前端分不出是哪一种
            throw new ApiException(
                $"无法连接 API（{http.BaseAddress}）。请确认 API 已启动，且它的 CORS 配置允许当前页面的地址。");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<EngineBlockTrace>(Json, ct)
                    ?? throw new ApiException("API 返回了空内容");

            throw await ToApiExceptionAsync(response, ct);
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
