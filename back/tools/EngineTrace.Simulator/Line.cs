using System.Text.Json.Nodes;

namespace EngineTrace.Simulator;

// 产线配置（设备侧）：每道工序由哪台设备做。和开发种子数据（DevDataSeeder）一致
// 设备只知道自己的编号和工序；要报什么参数、合格范围是多少，开工时由 MES 下发（见 WorkInstruction）
public static class Line
{
    public const string RoutingCode = "EB-HR10-V1";
    public const string Operator = "E1001";    // 操作工
    public const string Inspector = "E2001";   // 质检员：OP170 人工判定、报废挂起件

    public static readonly IReadOnlyList<Station> Stations =
    [
        new("OP10", "MC-10"), new("OP20", "MC-20"), new("OP30", "MC-30"), new("OP40", "MC-40"),
        new("OP50", "WS-50"), new("OP60", "LT-60"), new("OP70", "TM-70"), new("OP80", "RG-80"),
        new("OP90", "CT-90"), new("OP100", "MC-100"), new("OP110", "MC-110"), new("OP120", "MC-120"),
        new("OP130", "HN-130"), new("OP140", "WS-140"), new("OP150", "MS-150"), new("OP160", "LT-160"),
        new("OP170", "IS-170", Manual: true), new("OP180", "SC-180"),
    ];

    public static Station Get(string operationCode) => Stations.Single(s => s.OperationCode == operationCode);
}

// 一个工位。Manual = 人工判定工序（OP170），由质检员开工并填 OK / NG
public sealed record Station(string OperationCode, string EquipmentCode, bool Manual = false)
{
    public string Employee => Manual ? Line.Inspector : Line.Operator;
}

// 开工时 MES 下发的作业指令里的一个参数：名称、类型、单位、上下限
public sealed record ParameterInstruction(string Name, string Type, string? Unit, decimal? LowerLimit, decimal? UpperLimit)
{
    public bool IsText => Type == "BoreGrade";
    public bool IsJudged => LowerLimit is not null || UpperLimit is not null;

    public static IReadOnlyList<ParameterInstruction> FromStartResponse(ApiResponse start) =>
        (start.Body?["parameters"] as JsonArray ?? [])
            .Select(p => new ParameterInstruction(
                p!["name"]!.GetValue<string>(),
                p["type"]!.GetValue<string>(),
                p["unit"]?.GetValue<string>(),
                p["lowerLimit"]?.GetValue<decimal>(),
                p["upperLimit"]?.GetValue<decimal>()))
            .ToList();
}
