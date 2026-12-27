using System.Globalization;

namespace EngineTrace.Web.Models;

// 把枚举和数值转换成页面上显示的中文文本，术语和 docs/DomainAnalysis.md 的术语表一致
public static class DisplayText
{
    public static string ToText(this EngineBlockStatus status) => status switch
    {
        EngineBlockStatus.InProduction => "生产中",
        EngineBlockStatus.OnHold => "挂起",
        EngineBlockStatus.Scrapped => "报废",
        EngineBlockStatus.ReadyForAssembly => "可交付装配",
        _ => status.ToString()
    };

    public static string ToText(this RecordingMode mode) => mode switch
    {
        RecordingMode.HistoryOnly => "只记履历",
        RecordingMode.Measurement => "测量值判定",
        RecordingMode.ParameterRecording => "工艺参数",
        RecordingMode.ManualJudgment => "人工判定",
        _ => mode.ToString()
    };

    public static string ToText(this ParameterType type) => type switch
    {
        ParameterType.Temperature => "温度",
        ParameterType.Pressure => "压力",
        ParameterType.Duration => "时间",
        ParameterType.BoltTorque => "螺栓扭矩",
        ParameterType.BoltAngle => "螺栓角度",
        ParameterType.Dimension => "尺寸",
        ParameterType.Cleanliness => "清洁度",
        ParameterType.LeakRate => "泄漏值",
        ParameterType.BoreGrade => "缸孔等级",
        _ => type.ToString()
    };

    // 后端存的是 numeric(18,6)，2.0 会传成 2.000000：去掉多余的 0，固定用 "." 作小数点
    public static string Number(decimal value) =>
        value.ToString("0.######", CultureInfo.InvariantCulture);

    // 数值参数显示数值，文本参数（缸孔等级）显示文本
    public static string Value(this ParameterTrace p) =>
        p.Value is { } v ? Number(v) : p.TextValue ?? "—";

    // 合格范围：闭区间，等于边界算合格（规则 R11）；只有一边时写成 ≤ / ≥
    public static string Range(this ParameterTrace p) => (p.LowerLimit, p.UpperLimit) switch
    {
        ({ } lo, { } hi) => $"{Number(lo)} ~ {Number(hi)}",
        (null, { } hi) => $"≤ {Number(hi)}",
        ({ } lo, null) => $"≥ {Number(lo)}",
        _ => "只记录"
    };

    // 工厂时区，启动时由 Program.cs 按配置 Factory:TimeZone 设置
    public static TimeZoneInfo FactoryTimeZone { get; set; } = TimeZoneInfo.Utc;

    // API 返回 UTC 时间，统一按工厂时区显示；和服务器、浏览器各自设的时区无关
    public static string Time(DateTimeOffset? time) =>
        time is { } t
            ? TimeZoneInfo.ConvertTime(t, FactoryTimeZone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : "—";

    // 开工到完工的用时；没完工显示 "—"
    public static string Duration(this OperationTrace op)
    {
        if (op.EndedAt is not { } end)
            return "—";

        var span = end - op.StartedAt;
        return span.TotalSeconds switch
        {
            < 1 => "< 1 秒",
            < 60 => $"{(int)span.TotalSeconds} 秒",
            < 3600 => $"{span.Minutes} 分 {span.Seconds} 秒",
            _ => $"{(int)span.TotalHours} 小时 {span.Minutes} 分"
        };
    }
}
