using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Plugins.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EngineTrace.Api;

// 全局异常处理：把各层抛出的异常统一转成 HTTP 状态码 + ProblemDetails（RFC 9457 标准错误格式）
// 这样每个接口都不用写 try/catch，同一种错误在所有接口返回的格式都一样
public sealed class ExceptionHandling(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            // 调用方传的参数不合法：空 SN、空工单号等（Guard、ThrowIfNullOrWhiteSpace 抛出）
            ArgumentException => (StatusCodes.Status400BadRequest, "请求参数不合法"),

            // 引用的对象不存在：工单号、SN 查不到
            NotFoundException => (StatusCodes.Status404NotFound, "找不到对象"),

            // 和已有数据冲突：SN 重复、工单同时被修改
            ConflictException => (StatusCodes.Status409Conflict, "数据冲突"),

            // 两个请求同时用同一个 SN，都通过了 Application 层的查重，数据库唯一约束拒绝后一个
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => (StatusCodes.Status409Conflict, "数据冲突"),

            // 请求格式没问题，但业务规则不允许：超出计划数量、挂起件开工、跳序等
            DomainException => (StatusCodes.Status422UnprocessableEntity, "业务规则不允许"),

            // 插件不允许：如刀具寿命已到，不许开工
            PluginRejectionException ex => (StatusCodes.Status422UnprocessableEntity, $"插件 {ex.PluginName} 不允许"),

            // 其他都是程序 bug，交给框架默认处理（500，不把内部细节返回给调用方）
            _ => (0, "")
        };

        if (status == 0)
            return false;

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message }
        });
    }
}
