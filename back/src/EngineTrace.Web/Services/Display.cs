namespace EngineTrace.Web.Services;

// 页面上统一的显示格式：状态名称和颜色、时间、百分比
public static class Display
{
    public static string StatusText(string? status) => status switch
    {
        "InProduction" => "生产中",
        "OnHold" => "挂起",
        "Scrapped" => "报废",
        "ReadyForAssembly" => "可交付装配",
        _ => status ?? "",
    };

    // Bootstrap 的 badge 颜色
    public static string StatusBadge(string? status) => status switch
    {
        "InProduction" => "bg-primary",
        "OnHold" => "bg-warning text-dark",
        "Scrapped" => "bg-danger",
        "ReadyForAssembly" => "bg-success",
        _ => "bg-secondary",
    };

    public static string ResultBadge(string? result) => result switch
    {
        "OK" => "bg-success",
        "NG" => "bg-danger",
        _ => "bg-secondary",
    };

    public static string RecordingModeText(string mode) => mode switch
    {
        "HistoryOnly" => "只记履历",
        "Measurement" => "测量值判定",
        "ParameterRecording" => "工艺参数",
        "ManualJudgment" => "人工判定",
        _ => mode,
    };

    // 统一按本机时区显示
    public static string Time(DateTimeOffset? time) =>
        time?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "—";

    public static string Percent(decimal? rate) => rate is null ? "—" : $"{rate.Value * 100:0.##}%";

    // 数值去掉数据库补的尾零：80.004000 → 80.004
    public static string Number(decimal? value) => value is null ? "" : value.Value.ToString("0.######");

    public static string Limits(decimal? lower, decimal? upper) => (lower, upper) switch
    {
        (null, null) => "只记录",
        (not null, null) => $"≥ {Number(lower)}",
        (null, not null) => $"≤ {Number(upper)}",
        _ => $"{Number(lower)} – {Number(upper)}",
    };
}
