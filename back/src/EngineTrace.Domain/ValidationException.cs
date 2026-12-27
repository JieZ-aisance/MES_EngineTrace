namespace EngineTrace.Domain;

// 调用方传的数据不合法：必填项为空、格式不对、上报时间不合理等。Api 层捕获后返回 400
// 不用 ArgumentException：框架、LINQ（如 ToDictionary 遇到重复键）和程序 bug 也会抛它，
// 如果统一映射成 400，bug 会伪装成"请求参数不合法"，日志里也不会记成 500
// ArgumentException 只留给"不该发生"的情况：空 Guid、null、主数据配置错误
public class ValidationException : Exception
{
    // 非法输入的种类，见 Error.Kind
    public Error.Kind Kind { get; }

    public ValidationException(Error.Kind kind, string message) : base(message)
    {
        Kind = kind;
    }
}
