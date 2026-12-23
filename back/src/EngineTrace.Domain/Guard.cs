namespace EngineTrace.Domain;

// 构造参数的通用校验，所有领域类共用（包括不继承 Entity 的值对象）
// 文本为空、枚举值未定义：来自请求的数据可能这样，抛 ValidationException（400）
// Guid 为空：Id 都由程序生成，不会来自请求，出现就是 bug，抛 ArgumentException（500）
// 业务规则不满足才抛 DomainException（422）
internal static class Guard
{
    public static string NotEmpty(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ValidationException($"{paramName} 不能为空");

        return value.Trim();
    }

    public static Guid NotEmpty(Guid value, string paramName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("不能为空", paramName);

        return value;
    }

    public static TEnum Defined<TEnum>(TEnum value, string paramName) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new ValidationException($"{paramName} 是未知的 {typeof(TEnum).Name} 值：{value}");

        return value;
    }
}
