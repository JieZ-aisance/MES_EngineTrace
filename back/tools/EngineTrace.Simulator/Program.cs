using EngineTrace.Simulator;

// EngineTrace 设备模拟器：代替 PLC / CNC（Level 1–2）和现场终端，通过 HTTP 调用 MES
//
// 用法（先启动 API）：
//   dotnet run --project tools/EngineTrace.Simulator -- scenarios
//       跑 4 个验收场景 + 关键业务规则，逐项检查，失败时退出码为 1
//   dotnet run --project tools/EngineTrace.Simulator -- produce --count 30 --ng-rate 0.03 --delay 50
//       连续模拟生产 30 件；每道可判定工序有 3% 概率 NG；NG 件由质检员报废（--keep-held 则保留挂起）
//
// 通用选项：
//   --url <地址>          MES API 地址，默认 http://localhost:5054
//   --seed <整数>         随机数种子，用于复现同一批数据
//   --work-order <工单号>  produce 用已有工单，不导入新工单

var options = Options.Parse(args);
if (options.Command is null or "help" or "--help" or "-h")
{
    Console.WriteLine("""
        EngineTrace 设备模拟器
          scenarios                         跑验收场景（docs/DomainAnalysis.md 2.1 ⑤）
          produce [--count N] [--ng-rate P] [--delay MS] [--keep-held] [--work-order WO]
                                            连续模拟生产
        选项：--url http://localhost:5054  --seed 42
        """);
    return 0;
}

using var http = new HttpClient { BaseAddress = new Uri(options.Get("url", "http://localhost:5054")) };
var api = new ApiClient(http);
var random = options.Has("seed") ? new Random(int.Parse(options.Get("seed", "0"))) : new Random();
var device = new Device(api, new ValueGenerator(random), random);

try
{
    var ok = options.Command switch
    {
        "scenarios" => await new Scenarios(api, device, Console.Out).RunAsync(),
        "produce" => await new ProductionRun(api, device, random, Console.Out).RunAsync(
            count: int.Parse(options.Get("count", "20")),
            ngRate: double.Parse(options.Get("ng-rate", "0.03"), System.Globalization.CultureInfo.InvariantCulture),
            delayMs: int.Parse(options.Get("delay", "0")),
            scrapHeld: !options.Has("keep-held"),
            workOrderNumber: options.Has("work-order") ? options.Get("work-order", "") : null),
        _ => throw new ArgumentException($"未知命令 {options.Command}，用 help 查看用法"),
    };
    return ok ? 0 : 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"连不上 MES API（{http.BaseAddress}）：{ex.Message}。请先启动 EngineTrace.Api");
    return 2;
}

// 最简单的参数解析：第一个是命令，其余是 --名称 值 或 --开关
internal sealed record Options(string? Command, Dictionary<string, string?> Values)
{
    public static Options Parse(string[] args)
    {
        var values = new Dictionary<string, string?>();
        for (var i = 1; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--")) continue;
            var key = args[i][2..];
            var hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--");
            values[key] = hasValue ? args[++i] : null;
        }
        return new Options(args.Length > 0 ? args[0] : null, values);
    }

    public bool Has(string key) => Values.ContainsKey(key);

    public string Get(string key, string defaultValue) => Values.TryGetValue(key, out var v) && v is not null ? v : defaultValue;
}
