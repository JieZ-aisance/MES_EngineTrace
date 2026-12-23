namespace EngineTrace.Domain;

// 一道工序上报的一个参数值或测量值，数值和文本二选一
// 数值例：OP90 "预热温度" = 117 °C（只记录）；OP70 "螺栓 3 扭矩" = 52.4 N·m，范围 50–55（要判定）
// 文本例：OP130 "缸孔 1 等级" = "B"（只记录）
public class ProcessParameter : Entity
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int NameMaxLength = 100;
    public const int UnitMaxLength = 20;
    public const int TextValueMaxLength = 20;

    // 参数名称：同一道工序里可能有多个同类型参数（如 10 颗螺栓的扭矩），靠名称区分
    public string Name { get; private set; } = null!;

    public ParameterType Type { get; private set; }

    // 数值：用 decimal 不用 double，避免 0.1 + 0.2 这类二进制误差影响上下限判定
    // 文本参数时为 null
    public decimal? Value { get; private set; }

    // 文本值：如缸孔等级 "A" / "B" / "C"；数值参数时为 null
    public string? TextValue { get; private set; }

    // 单位：由上报方给出（Duration 可能是 s 也可能是 min，不能从类型推断）
    // 文本参数没有单位，为 null
    public string? Unit { get; private set; }

    // 上下限：都为 null 表示只记录不判定（OP50、OP90）；
    // 允许只有一边，例如泄漏值、清洁度只有上限；文本参数没有上下限
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }

    // F5：对比上下限得出 OK / NG；没有上下限（含文本参数）时为 null
    public InspectionResult? Result { get; private set; }

    public bool IsText => TextValue is not null;

    public bool IsJudged => Result is not null;

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private ProcessParameter() { }

    // 数值参数
    public ProcessParameter(
        string name,
        ParameterType type,
        decimal value,
        string unit,
        decimal? lowerLimit = null,
        decimal? upperLimit = null)
    {
        Type = Error.Defined(type, nameof(type));
        if (type.IsText())
            throw new ArgumentException($"{type} 用文本值上报，请使用文本参数的构造函数", nameof(type));
        if (lowerLimit > upperLimit)
            throw new ArgumentException($"下限 {lowerLimit} 不能大于上限 {upperLimit}");

        Name = Error.NotEmpty(name, NameMaxLength, nameof(name));
        Unit = Error.NotEmpty(unit, UnitMaxLength, nameof(unit));
        Value = value;
        LowerLimit = lowerLimit;
        UpperLimit = upperLimit;
        Result = Evaluate(value, lowerLimit, upperLimit);
    }

    // 文本参数：只记录不判定，如 OP130 缸孔等级
    public ProcessParameter(string name, ParameterType type, string textValue)
    {
        Type = Error.Defined(type, nameof(type));
        if (!type.IsText())
            throw new ArgumentException($"{type} 用数值上报，请使用数值参数的构造函数", nameof(type));

        Name = Error.NotEmpty(name, NameMaxLength, nameof(name));
        TextValue = NormalizeText(type, Error.NotEmpty(textValue, TextValueMaxLength, nameof(textValue)));
    }

    // 缸孔等级是 1 个字母，统一转大写："b " → "B"
    private static string NormalizeText(ParameterType type, string text)
    {
        var upper = text.ToUpperInvariant();

        if (type == ParameterType.BoreGrade && upper is not [>= 'A' and <= 'Z'])
            throw new ValidationException(Error.Kind.InvalidFormat, $"缸孔等级只能是 1 个字母，收到 \"{text}\"");

        return upper;
    }

    // 值在 [下限, 上限] 闭区间内为 OK，等于边界值也算合格
    private static InspectionResult? Evaluate(decimal value, decimal? lower, decimal? upper)
    {
        if (lower is null && upper is null)
            return null;

        bool withinLower = lower is null || value >= lower;
        bool withinUpper = upper is null || value <= upper;

        return withinLower && withinUpper ? InspectionResult.OK : InspectionResult.NG;
    }
}
