namespace EngineTrace.Domain;

// 设备完工时上报的一个值：只有"名称 + 值"
// 类型、单位、上下限都不由设备给，而是按名称从工序的参数规格（ParameterSpec）里取，判定标准不受上报方影响
// 数值和文本二选一：缸孔等级报 TextValue = "B"，其余报 Value
public sealed record ReportedValue
{
    public string Name { get; }
    public decimal? Value { get; }
    public string? TextValue { get; }

    public ReportedValue(string name, decimal? value = null, string? textValue = null)
    {
        Name = Error.NotEmpty(name, ParameterSpec.NameMaxLength, nameof(name));

        // 格式问题（调用方传错），抛 ValidationException；和规格对不上（如该报文本却报了数值）由 OperationRecord 判断
        if ((value is null) == (textValue is null))
            throw new ValidationException(Error.Kind.InvalidFormat, $"参数 {Name} 的数值和文本值必须填且只填一个");

        Value = value;
        TextValue = textValue;
    }
}
