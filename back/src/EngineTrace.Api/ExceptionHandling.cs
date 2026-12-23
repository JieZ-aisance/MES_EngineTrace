using EngineTrace.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace EngineTrace.Api;

// 全局异常处理：把各层抛出的异常统一转成 HTTP 状态码 + ProblemDetails（RFC 9457 标准错误格式）
// 这样每个接口都不用写 try/catch，同一种错误在所有接口返回的格式都一样
// Api 不引用 Domain，不直接认异常类型：由 Application 的 ErrorClassifier 先分类，这里只把分类转成状态码
public sealed class ExceptionHandling(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = ErrorClassifier.Classify(exception) switch
        {
            // 调用方传的参数不合法：空 SN、上报格式不对、上报时间晚于服务器时间等
            // 只有 ValidationException 属于这一类：ArgumentException 也可能是框架或程序 bug 抛的，那些要走 500
            ErrorCategory.Validation => (StatusCodes.Status400BadRequest, "请求参数不合法"),

            // 引用的对象不存在：工单号、SN 查不到
            ErrorCategory.NotFound => (StatusCodes.Status404NotFound, "找不到对象"),

            // 和已有数据冲突：SN 重复、工单同时被修改
            // 数据库唯一约束冲突由各 Handler 转成 ConflictException，Api 不认识数据库错误码
            ErrorCategory.Conflict => (StatusCodes.Status409Conflict, "数据冲突"),

            // 请求格式没问题，但业务规则不允许：超出计划数量、挂起件开工、跳序等
            ErrorCategory.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "业务规则不允许"),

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
