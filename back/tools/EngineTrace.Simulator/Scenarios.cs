using System.Text.Json.Nodes;

namespace EngineTrace.Simulator;

// 验收场景（docs/DomainAnalysis.md 2.1 ⑤）+ 几条关键业务规则，逐项检查接口返回
// 每次运行导入一张新工单、用新的 SN，不依赖也不影响已有数据
public sealed class Scenarios(ApiClient api, Device device, TextWriter output)
{
    private readonly List<(string Name, bool Ok, string Detail)> _checks = [];
    private readonly string _runId = DateTime.Now.ToString("yyMMddHHmmss");
    private string _workOrder = null!;
    private int _snCounter;

    public async Task<bool> RunAsync()
    {
        _workOrder = $"WO-SIM-{_runId}";
        var import = await api.ImportWorkOrderAsync(_workOrder, plannedQuantity: 10, Line.RoutingCode);
        if (!Check("导入工单 " + _workOrder, import.Status == 201, import))
            return Summary();

        var sn1 = await Scenario1_NormalFlow();
        await Scenario2_QualityGate();
        await Scenario3_NoSkipping();
        await Scenario4_Trace(sn1);
        await Rule_ManualJudgmentNeedsInspector();
        await Rule_AllParametersMustBeReported();

        return Summary();
    }

    // 场景 1：正常流转，OP10–OP180 全部合格 → 放行，状态为可交付装配
    private async Task<string> Scenario1_NormalFlow()
    {
        Section("场景 1：正常流转");
        var sn = await NewBlockAsync();

        var runs = await RunStationsAsync(sn, Line.Stations);
        Check("18 道工序全部开工、完工成功", runs.All(r => r.Succeeded), string.Join("；", runs.Where(r => !r.Succeeded)));
        Check("每道工序结果都是 OK", runs.All(r => r.Result == "OK"), string.Join("；", runs.Where(r => r.Result != "OK")));

        var release = await api.ReleaseAsync(sn, "RK-SIM");
        Check("放行返回 204", release.Status == 204, release);

        var trace = await api.GetTraceAsync(sn);
        Check("状态为 ReadyForAssembly", trace["status"] == "ReadyForAssembly", trace["status"]);
        return sn;
    }

    // 场景 2：OP60 泄漏超差 → 自动挂起 → 开工 OP70 被拒 → 质检员判定报废
    private async Task Scenario2_QualityGate()
    {
        Section("场景 2：质量门禁");
        var sn = await NewBlockAsync();
        await RunStationsAsync(sn, Line.Stations.TakeWhile(s => s.OperationCode != "OP60"));

        var op60 = await device.RunAsync(sn, Line.Get("OP60"), makeNg: true);
        Check("OP60 超差判 NG", op60.Result == "NG", op60);
        Check("缸体自动挂起（OnHold）", op60.BlockStatus == "OnHold", op60.BlockStatus);

        var op70 = await api.StartAsync(sn, "OP70", "TM-70", Line.Operator);
        Check("挂起件开工 OP70 → 422", op70.Status == 422, op70);

        var byOperator = await api.ScrapAsync(sn, Line.Operator);
        Check("操作工判报废 → 422", byOperator.Status == 422, byOperator);

        var byInspector = await api.ScrapAsync(sn, Line.Inspector);
        Check("质检员判报废 → 204", byInspector.Status == 204, byInspector);

        var trace = await api.GetTraceAsync(sn);
        Check("状态为 Scrapped，记录了判定人", trace["status"] == "Scrapped"
              && trace.Body?["scrappedBy"]?["employeeNumber"]?.GetValue<string>() == Line.Inspector, trace["status"]);
    }

    // 场景 3：完成 OP40 后直接开工 OP60（跳过 OP50）→ 被拒绝
    private async Task Scenario3_NoSkipping()
    {
        Section("场景 3：防跳序");
        var sn = await NewBlockAsync();
        await RunStationsAsync(sn, Line.Stations.TakeWhile(s => s.OperationCode != "OP50"));

        var skip = await api.StartAsync(sn, "OP60", "LT-60", Line.Operator);
        Check("跳过 OP50 开工 OP60 → 422，提示 OP50", skip.Status == 422 && skip.Detail?.Contains("OP50") == true, skip);

        var inOrder = await api.StartAsync(sn, "OP50", "WS-50", Line.Operator);
        Check("按顺序开工 OP50 → 200（缸体没有被锁死）", inOrder.Status == 200, inOrder);
    }

    // 场景 4：查询场景 1 的缸体 → 18 道工序的完整履历，包括 OP70 每颗螺栓的扭矩
    private async Task Scenario4_Trace(string sn)
    {
        Section("场景 4：追溯查询");
        var trace = await api.GetTraceAsync(sn);
        var ops = trace.Body?["operations"] as JsonArray ?? [];

        Check("履历有 18 道工序", ops.Count == 18, ops.Count);
        var codes = ops.Select(o => o!["operationCode"]!.GetValue<string>()).ToList();
        Check("工序按路线顺序排列", codes.SequenceEqual(Line.Stations.Select(s => s.OperationCode)), string.Join(",", codes));

        var op70 = ops.FirstOrDefault(o => o!["operationCode"]!.GetValue<string>() == "OP70");
        var parameters = op70?["parameters"] as JsonArray ?? [];
        var torques = parameters.Count(p => p!["type"]!.GetValue<string>() == "BoltTorque");
        Check("OP70 有 10 颗螺栓的扭矩", torques == 10, torques);
        Check("OP70 参数按规格顺序（第一个是螺栓 1 扭矩）",
            parameters.FirstOrDefault()?["name"]?.GetValue<string>() == "螺栓 1 扭矩",
            parameters.FirstOrDefault()?["name"]);
        Check("每颗螺栓都带 MES 定义的上下限",
            parameters.All(p => p!["lowerLimit"] is not null && p["upperLimit"] is not null), "");
    }

    // 规则：人工判定工序（OP170）只能由质检员开工
    private async Task Rule_ManualJudgmentNeedsInspector()
    {
        Section("规则：OP170 只能由质检员开工");
        var sn = await NewBlockAsync();
        await RunStationsAsync(sn, Line.Stations.TakeWhile(s => s.OperationCode != "OP170"));

        var byOperator = await api.StartAsync(sn, "OP170", "IS-170", Line.Operator);
        Check("操作工开工 OP170 → 422", byOperator.Status == 422, byOperator);

        var byInspector = await device.RunAsync(sn, Line.Get("OP170"));
        Check("质检员开工、判 OK → 200", byInspector.Succeeded && byInspector.Result == "OK", byInspector);
    }

    // 规则：上报值必须和参数规格一一对上（漏报、名称写错都拒绝）
    private async Task Rule_AllParametersMustBeReported()
    {
        Section("规则：参数必须报全、名称必须对");
        var sn = await NewBlockAsync();
        await RunStationsAsync(sn, Line.Stations.TakeWhile(s => s.OperationCode != "OP60"));

        var start = await api.StartAsync(sn, "OP60", "LT-60", Line.Operator);
        Check("开工 OP60 下发程序号和 2 个检验项",
            start["programNumber"] is not null && ParameterInstruction.FromStartResponse(start).Count == 2, start["programNumber"]);

        var missing = await api.CompleteAsync(sn, "OP60", [new ReportedValue("油道泄漏", 1.0m)]);
        Check("漏报水道泄漏 → 422", missing.Status == 422 && missing.Detail?.Contains("水道泄漏") == true, missing);

        var typo = await api.CompleteAsync(sn, "OP60",
            [new ReportedValue("油道泄露", 1.0m), new ReportedValue("水道泄漏", 1.0m)]);
        Check("名称写错（泄露）→ 422", typo.Status == 422 && typo.Detail?.Contains("油道泄露") == true, typo);

        var ok = await api.CompleteAsync(sn, "OP60",
            [new ReportedValue("油道泄漏", 1.0m), new ReportedValue("水道泄漏", 1.0m)]);
        Check("报全且名称正确 → 200", ok.Status == 200, ok);
    }

    // ---------- 工具 ----------

    private async Task<string> NewBlockAsync()
    {
        var sn = $"SIM-{_runId}-{++_snCounter:00}";
        var create = await api.CreateEngineBlockAsync(_workOrder, sn, $"CB-SIM-{_runId}");
        Check($"生成 SN {sn}", create.Status == 201, create);
        return sn;
    }

    private async Task<List<OperationRun>> RunStationsAsync(string sn, IEnumerable<Station> stations)
    {
        var runs = new List<OperationRun>();
        foreach (var station in stations)
        {
            var run = await device.RunAsync(sn, station);
            runs.Add(run);
            if (!run.Succeeded)
            {
                Check($"{station.OperationCode} 正常完工", false, run);
                break;
            }
        }
        return runs;
    }

    private void Section(string title) => output.WriteLine($"\n== {title}");

    private bool Check(string name, bool ok, object? detail)
    {
        _checks.Add((name, ok, detail?.ToString() ?? ""));
        output.WriteLine(ok ? $"  [通过] {name}" : $"  [失败] {name}  →  {detail}");
        return ok;
    }

    private bool Summary()
    {
        var failed = _checks.Count(c => !c.Ok);
        output.WriteLine($"\n共 {_checks.Count} 项检查，通过 {_checks.Count - failed}，失败 {failed}");
        return failed == 0;
    }
}
