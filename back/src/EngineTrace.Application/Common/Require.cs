using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using EngineTrace.Domain;

namespace EngineTrace.Application.Common;

// Handler 入口的必填检查。代替 ArgumentException.ThrowIfNullOrWhiteSpace：
// 请求字段为空是调用方传错，要抛 ValidationException（400），而不是 ArgumentException
internal static class Require
{
    // paramName 由编译器自动填成调用处的表达式，如 "command.SerialNumber"，只保留最后一段
    public static void NotEmpty(
        [NotNull] string? value, [CallerArgumentExpression(nameof(value))] string paramName = "")
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ValidationException(Error.Kind.Empty, $"{paramName[(paramName.LastIndexOf('.') + 1)..]} 不能为空");
    }
}
