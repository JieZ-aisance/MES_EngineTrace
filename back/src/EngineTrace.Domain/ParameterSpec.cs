namespace EngineTrace.Domain;

// 参数规格：一道工序要上报哪个参数、单位是什么、合格范围是多少
// 由工艺工程师维护的主数据（挂在工艺路线的工序下），不由设备上报：
// 设备只报"名称 + 值"，类型、单位、上下限都从这里取，判定标准不受上报方影响
//
// 例：OP60 ("油道泄漏", LeakRate, "cc/min", null, 2.0)   → 测量值，超上限即 NG
//     OP90 ("预热温度", Temperature, "°C", null, null)   → 只记录不判定
//     OP130 ("缸孔 1 等级", BoreGrade, null, null, null) → 文本值，只记录
//
// 值对象：没有自己的身份，字段都相同就是同一个规格；创建后不可修改
public sealed record ParameterSpec
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int NameMaxLength = 100;
    public const int UnitMaxLength = 20;

    // 参数名称：完工时靠它和设备上报的值对上，同一道工序内不能重复（由 RoutingOperation 检查）
    public string Name { get; }

    public ParameterType Type { get; }

    // 数值参数必须有单位；文本参数（缸孔等级）没有单位，为 null
    public string? Unit { get; }

    // 上下限都为 null 表示只记录不判定；允许只有一边，例如泄漏值只有上限
    public decimal? LowerLimit { get; }
    public decimal? UpperLimit { get; }

    // 有上下限就要判定 OK / NG
    public bool IsJudged => LowerLimit is not null || UpperLimit is not null;

    public ParameterSpec(
        string name,
        ParameterType type,
        string? unit = null,
        decimal? lowerLimit = null,
        decimal? upperLimit = null)
    {
        Type = Error.Defined(type, nameof(type));
        Name = Error.NotEmpty(name, NameMaxLength, nameof(name));

        if (type.IsText())
        {
            // 文本值没有大小，没法比上下限，也没有单位
            if (unit is not null)
                throw new ArgumentException($"{type} 用文本值上报，不能有单位", nameof(unit));
            if (lowerLimit is not null || upperLimit is not null)
                throw new ArgumentException($"{type} 用文本值上报，不能有上下限");
        }
        else
        {
            Unit = Error.NotEmpty(unit!, UnitMaxLength, nameof(unit));
        }

        if (lowerLimit > upperLimit)
            throw new ArgumentException($"下限 {lowerLimit} 不能大于上限 {upperLimit}");

        LowerLimit = lowerLimit;
        UpperLimit = upperLimit;
    }
}
