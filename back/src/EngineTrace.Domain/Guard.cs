namespace EngineTrace.Domain;

// 构造参数的通用校验，所有领域类共用（包括不继承 Entity 的值对象）
// 参数不合法属于调用方传错，抛 ArgumentException；业务规则不满足才抛 DomainException
internal static class Guard
{
    public static string NotEmpty(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("不能为空", paramName);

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
            throw new ArgumentOutOfRangeException(paramName, value, $"未知的 {typeof(TEnum).Name} 值");

        return value;
    }
}
