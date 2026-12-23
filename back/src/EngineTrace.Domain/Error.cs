namespace EngineTrace.Domain;

// 领域层的非法输入：有哪几种，以及构造参数的通用校验方法，所有领域类共用（包括不继承 Entity 的值对象）
// 文本为空或超长、枚举值未定义：来自请求的数据可能这样，抛 ValidationException（400）
// Guid 为空：Id 都由程序生成，不会来自请求，出现就是 bug，抛 ArgumentException（500）
// 业务规则不满足才抛 DomainException（422）
public static class Error
{
    // 非法输入的种类：随 ValidationException 一起抛出，调用方（如设备）可以按种类处理，不用解析中文消息
    public enum Kind
    {
        Empty,           // 必填项为空
        TooLong,         // 超过最大长度（和数据库列长度一致）
        UndefinedValue,  // 枚举值未定义
        InvalidFormat,   // 格式不对：数值和文本都填、缸孔等级不是 1 个字母等
        OutOfRange,      // 数值超出范围：计划数量 ≤ 0 等
        InvalidTime,     // 时间不合理：完工早于开工、晚于服务器时间等
    }

    // 最大长度是必填参数：每个文本字段都要对应数据库列的长度（常量定义在各实体里，如 EngineBlock.SerialNumberMaxLength），漏写就编译不过
    // 按去掉首尾空格后的长度判断，因为存进数据库的是去掉空格后的值
    internal static string NotEmpty(string value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ValidationException(Kind.Empty, $"{paramName} 不能为空");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ValidationException(Kind.TooLong, $"{paramName} 最长 {maxLength} 个字符，收到 {trimmed.Length} 个");

        return trimmed;
    }

    internal static Guid NotEmpty(Guid value, string paramName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("不能为空", paramName);

        return value;
    }

    internal static TEnum Defined<TEnum>(TEnum value, string paramName) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new ValidationException(Kind.UndefinedValue, $"{paramName} 是未知的 {typeof(TEnum).Name} 值：{value}");

        return value;
    }
}
