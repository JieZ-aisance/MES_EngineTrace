namespace EngineTrace.Domain;

// 一道工序上报的一个参数值或测量值
// 例：OP90 "预热温度" = 117 °C（只记录）；OP70 "螺栓 3 扭矩" = 52.4 N·m，范围 50–55（要判定）
public class ProcessParameter : Entity
{
    // 参数名称：同一道工序里可能有多个同类型参数（如 10 颗螺栓的扭矩），靠名称区分
    public string Name { get; private set; } = null!;

    public ParameterType Type { get; private set; }

    // 实际值：用 decimal 不用 double，避免 0.1 + 0.2 这类二进制误差影响上下限判定
    public decimal Value { get; private set; }

    // 单位：由上报方给出（Duration 可能是 s 也可能是 min，不能从类型推断）
    public string Unit { get; private set; } = null!;

    // 上下限：都为 null 表示只记录不判定（OP50、OP90）；
    // 允许只有一边，例如泄漏值、清洁度只有上限
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }

    // F5：对比上下限得出 OK / NG；没有上下限时为 null
    public InspectionResult? Result { get; private set; }

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private ProcessParameter() { }

    public ProcessParameter(
        string name,
        ParameterType type,
        decimal value,
        string unit,
        decimal? lowerLimit = null,
        decimal? upperLimit = null)
    {
        if (lowerLimit > upperLimit)
            throw new ArgumentException($"下限 {lowerLimit} 不能大于上限 {upperLimit}");

        Name = Guard.NotEmpty(name, nameof(name));
        Unit = Guard.NotEmpty(unit, nameof(unit));
        Type = Guard.Defined(type, nameof(type));
        Value = value;
        LowerLimit = lowerLimit;
        UpperLimit = upperLimit;
        Result = Evaluate(value, lowerLimit, upperLimit);
    }

    public bool IsJudged => Result is not null;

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
