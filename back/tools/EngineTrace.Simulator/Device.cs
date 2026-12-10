namespace EngineTrace.Simulator;

// 一台设备做一道工序的完整过程：扫码请求开工（互锁）→ 按 MES 下发的指令加工、测量 → 上报完工
public sealed class Device(ApiClient api, ValueGenerator values, Random random)
{
    // makeNg：让这道工序判 NG。测量值工序随机挑一个检验项超差；人工判定工序由质检员判 NG
    // 只记履历、工艺参数工序不判定，makeNg 对它们无效
    public async Task<OperationRun> RunAsync(string sn, Station station, bool makeNg = false, string? employee = null)
    {
        var start = await api.StartAsync(sn, station.OperationCode, station.EquipmentCode, employee ?? station.Employee);

        // 刀具管理插件拒绝开工（刀具寿命到了）：像现场操作工一样换刀，再开工一次
        if (start.Status == 422 && start.Detail?.Contains("请先换刀") == true && await ChangeWornToolsAsync(station))
            start = await api.StartAsync(sn, station.OperationCode, station.EquipmentCode, employee ?? station.Employee);

        if (!start.IsSuccess)
            return new OperationRun(station.OperationCode, start, null, []);

        var instructions = ParameterInstruction.FromStartResponse(start);
        var judged = instructions.Where(p => p.IsJudged).ToList();
        var ngTarget = makeNg && judged.Count > 0 ? judged[random.Next(judged.Count)] : null;

        var reported = instructions.Select(p => values.Generate(p, makeNg: p == ngTarget)).ToList();
        string? manualResult = station.Manual ? (makeNg ? "NG" : "OK") : null;

        var complete = await api.CompleteAsync(sn, station.OperationCode, reported, manualResult);
        return new OperationRun(station.OperationCode, start, complete, reported);
    }

    // 把这台设备上寿命到了的刀都换掉；换成功至少一把返回 true
    private async Task<bool> ChangeWornToolsAsync(Station station)
    {
        var tools = await api.GetToolsAsync(station.EquipmentCode);
        if (!tools.IsSuccess || tools.Body is not System.Text.Json.Nodes.JsonArray list)
            return false;

        var changed = false;
        foreach (var tool in list)
        {
            if (tool?["wornOut"]?.GetValue<bool>() != true)
                continue;

            var code = tool["toolCode"]!.GetValue<string>();
            var result = await api.ChangeToolAsync(code, Line.Operator);
            Console.WriteLine($"    [换刀] {station.EquipmentCode} {code}：{(result.IsSuccess ? "已换刀" : result.ToString())}");
            changed |= result.IsSuccess;
        }
        return changed;
    }

    // 这道工序能不能判 NG：有带上下限的检验项，或者是人工判定
    // 开工前不知道检验项，按工位配置判断：测量值工序 OP60 / OP70 / OP150 / OP160，人工判定 OP170
    public static bool CanBeNg(Station station) =>
        station.Manual || station.OperationCode is "OP60" or "OP70" or "OP150" or "OP160";
}

public sealed record OperationRun(string OperationCode, ApiResponse Start, ApiResponse? Complete, IReadOnlyList<ReportedValue> Reported)
{
    public bool Succeeded => Start.IsSuccess && Complete is { IsSuccess: true };
    public string? Result => Complete?["result"];
    public string? BlockStatus => Complete?["blockStatus"];

    public override string ToString() =>
        !Start.IsSuccess ? $"{OperationCode} 开工 {Start}"
        : Complete is { IsSuccess: false } ? $"{OperationCode} 完工 {Complete}"
        : $"{OperationCode} {Result}";
}
