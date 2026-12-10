namespace EngineTrace.Simulator;

// 按 MES 下发的参数规格生成"测量值"：
// - 有上下限：合格时落在范围中间 80% 内；要制造 NG 时超出范围一点
// - 只记录（没有上下限）：按参数类型给一个看起来合理的值
// - 文本（缸孔等级）：A / B / C 随机
public sealed class ValueGenerator(Random random)
{
    private static readonly string[] BoreGrades = ["A", "B", "C"];

    public ReportedValue Generate(ParameterInstruction spec, bool makeNg)
    {
        if (spec.IsText)
            return new ReportedValue(spec.Name, TextValue: BoreGrades[random.Next(BoreGrades.Length)]);

        if (!spec.IsJudged)
            return new ReportedValue(spec.Name, Round(Typical(spec.Type)));

        return new ReportedValue(spec.Name, Round(makeNg ? OutOfRange(spec) : WithinRange(spec)));
    }

    private decimal WithinRange(ParameterInstruction spec)
    {
        // 只有上限（如泄漏值）：在 [0, 上限 × 0.8] 内
        var lower = spec.LowerLimit ?? 0m;
        var upper = spec.UpperLimit ?? lower * 1.2m;
        var margin = (upper - lower) * 0.1m;
        return lower + margin + (decimal)random.NextDouble() * (upper - lower - 2 * margin);
    }

    private decimal OutOfRange(ParameterInstruction spec)
    {
        // 有上限就超上限，否则低于下限；超出量为范围宽度的 10%–50%
        var width = (spec.UpperLimit ?? 0m) - (spec.LowerLimit ?? 0m);
        if (width <= 0) width = Math.Abs(spec.UpperLimit ?? spec.LowerLimit ?? 1m);
        var over = width * (0.1m + (decimal)random.NextDouble() * 0.4m);

        return spec.UpperLimit is not null ? spec.UpperLimit.Value + over : spec.LowerLimit!.Value - over;
    }

    private decimal Typical(string type) => type switch
    {
        "Temperature" => 55m + (decimal)random.NextDouble() * 70m,
        "Pressure" => 8m + (decimal)random.NextDouble() * 6m,
        "Duration" => 30m + (decimal)random.NextDouble() * 30m,
        "Cleanliness" => (decimal)random.NextDouble() * 5m,
        _ => (decimal)random.NextDouble() * 100m,
    };

    private static decimal Round(decimal value) => Math.Round(value, 3);
}
