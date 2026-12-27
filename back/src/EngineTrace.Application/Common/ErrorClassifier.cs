using EngineTrace.Domain;

namespace EngineTrace.Application.Common;

// 异常的分类：Api 据此决定 HTTP 状态码
// 放在 Application：Api 不引用 Domain，认不出 DomainException、ValidationException；
// "哪种异常属于哪一类"只在这里写一次
public enum ErrorCategory
{
    Validation,     // 调用方传的数据不合法 → 400
    NotFound,       // 引用的对象不存在 → 404
    Conflict,       // 和已有数据冲突，或同时修改 → 409
    BusinessRule,   // 格式没问题，但业务规则不允许 → 422
    Unexpected,     // 其他都是程序 bug → 500
}

public static class ErrorClassifier
{
    public static ErrorCategory Classify(Exception exception) => exception switch
    {
        ValidationException => ErrorCategory.Validation,
        NotFoundException => ErrorCategory.NotFound,
        ConflictException => ErrorCategory.Conflict,
        DomainException => ErrorCategory.BusinessRule,
        _ => ErrorCategory.Unexpected,
    };
}
