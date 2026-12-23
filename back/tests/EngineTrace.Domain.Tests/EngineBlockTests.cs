namespace EngineTrace.Domain.Tests;

// 对应 DomainAnalysis.md 2.1 ⑤ 验收场景，以及完工记录方式、报废权限的规则
public class EngineBlockTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 29, 8, 0, 0, TimeSpan.Zero);

    // 第 n 道工序在 T0 + n 分钟开工、1 分钟内完工，保证开工时间不早于上一道的完工时间（R19）
    private static DateTimeOffset At(int n) => T0.AddMinutes(n);

    // OP10–OP180，记录方式按 DomainAnalysis.md 2.1 ②
    private static readonly Routing Routing = new("EB-V1", "缸体线", new[]
    {
        Op(10, RecordingMode.HistoryOnly),  Op(20, RecordingMode.HistoryOnly),
        Op(30, RecordingMode.HistoryOnly),  Op(40, RecordingMode.HistoryOnly),
        Op(50, RecordingMode.ParameterRecording),
        Op(60, RecordingMode.Measurement),
        Op(70, RecordingMode.Measurement),
        Op(80, RecordingMode.HistoryOnly),
        Op(90, RecordingMode.ParameterRecording),
        Op(100, RecordingMode.HistoryOnly), Op(110, RecordingMode.HistoryOnly),
        Op(120, RecordingMode.HistoryOnly),
        Op(130, RecordingMode.ParameterRecording),
        Op(140, RecordingMode.HistoryOnly),
        Op(150, RecordingMode.Measurement),
        Op(160, RecordingMode.Measurement),
        Op(170, RecordingMode.ManualJudgment),
        Op(180, RecordingMode.HistoryOnly),
    });

    // 开工时用的设备：类型和路线里这道工序要求的一致（R18）
    private static Equipment EquipmentFor(string code) =>
        new($"EQ-{code}", "测试设备", Routing.Find(code)!.EquipmentType);
    private static readonly Employee Operator = new("E001", "三", "张", EmployeeRole.Operator);
    private static readonly Employee Inspector = new("Q001", "四", "李", EmployeeRole.Inspector);

    // 参数规格：OP70 是 10 颗螺栓的扭矩；其他测量值工序是一个泄漏值；工艺参数工序是一个温度
    private static RoutingOperation Op(int n, RecordingMode mode) => new(n, $"OP{n}", $"工序{n}", EquipmentTypeOf(n), mode, mode switch
    {
        RecordingMode.Measurement when n == 70 => Enumerable.Range(1, 10)
            .Select(i => new ParameterSpec($"螺栓 {i} 扭矩", ParameterType.BoltTorque, "N·m", 50m, 55m)),
        RecordingMode.Measurement => [new ParameterSpec("油道泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 2.0m)],
        RecordingMode.ParameterRecording => [new ParameterSpec("温度", ParameterType.Temperature, "°C")],
        _ => null,
    });

    // 每道工序的设备类型，和 docs/DomainAnalysis.md 的 EquipmentType 表一致
    private static EquipmentType EquipmentTypeOf(int n) => n switch
    {
        50 or 140 => EquipmentType.Washer,
        60 or 160 => EquipmentType.LeakTester,
        70 => EquipmentType.TighteningMachine,
        80 => EquipmentType.RougheningMachine,
        90 => EquipmentType.CoatingMachine,
        130 => EquipmentType.HoningMachine,
        150 => EquipmentType.MeasuringStation,
        170 => EquipmentType.InspectionStation,
        180 => EquipmentType.ScanStation,
        _ => EquipmentType.MachiningCenter,
    };

    private static EngineBlock NewBlock(string sn) =>
        new WorkOrder("WO-TEST", "HR10", 1, Routing.Id).CreateEngineBlock(sn, "CAST-2026-001");

    // 设备只报名称和值，上限 2.0 来自路线里的参数规格
    private static ReportedValue Leak(decimal value) => new("油道泄漏", value);

    // 按记录方式给出一组合格的上报内容
    private static void RunPassing(EngineBlock block, int n)
    {
        var code = $"OP{n}";
        var mode = Routing.Find(code)!.RecordingMode;
        var employee = mode == RecordingMode.ManualJudgment ? Inspector : Operator;
        block.StartOperation(Routing, code, EquipmentFor(code), employee, At(n));

        switch (mode)
        {
            case RecordingMode.HistoryOnly:
                block.CompleteOperation(Routing, code, At(n).AddMinutes(1), []);
                break;
            case RecordingMode.ParameterRecording:
                block.CompleteOperation(Routing, code, At(n).AddMinutes(1), [new ReportedValue("温度", 60m)]);
                break;
            case RecordingMode.Measurement when n == 70:
                block.CompleteOperation(Routing, code, At(n).AddMinutes(1), Enumerable.Range(1, 10)
                    .Select(i => new ReportedValue($"螺栓 {i} 扭矩", 52m)));
                break;
            case RecordingMode.Measurement:
                block.CompleteOperation(Routing, code, At(n).AddMinutes(1), [Leak(1.0m)]);
                break;
            case RecordingMode.ManualJudgment:
                block.CompleteOperation(Routing, code, At(n).AddMinutes(1), [], InspectionResult.OK);
                break;
        }
    }

    private static readonly int[] AllOps = Routing.Operations.Select(o => o.Sequence).ToArray();

    // ---------- 验收场景 ----------

    [Fact]
    public void Scenario1_AllPassed_CanBeReleased()
    {
        var block = NewBlock("SN-001");

        foreach (var n in AllOps)
            RunPassing(block, n);
        block.Release(Routing, "RACK-01");

        Assert.Equal(EngineBlockStatus.ReadyForAssembly, block.Status);
        Assert.Equal("RACK-01", block.RackNumber);
    }

    [Fact]
    public void Scenario2_LeakNg_HoldsBlock_RejectsNextOperation_InspectorScraps()
    {
        var block = NewBlock("SN-002");
        foreach (var n in new[] { 10, 20, 30, 40, 50 })
            RunPassing(block, n);

        block.StartOperation(Routing, "OP60", EquipmentFor("OP60"), Operator, At(60));
        block.CompleteOperation(Routing, "OP60", At(60).AddMinutes(2), [Leak(3.2m)]);

        Assert.Equal(InspectionResult.NG, block.Operations[^1].Result);
        Assert.Equal(EngineBlockStatus.OnHold, block.Status);
        Assert.Throws<DomainException>(() =>
            block.StartOperation(Routing, "OP70", EquipmentFor("OP70"), Operator, At(70).AddMinutes(3)));

        block.Scrap(Inspector, At(80));

        Assert.Equal(EngineBlockStatus.Scrapped, block.Status);
        Assert.Equal(Inspector.Id, block.ScrappedByEmployeeId);
        Assert.Equal(At(80), block.ScrappedAt);
    }

    [Fact]
    public void Scenario3_SkippingOperation_IsRejected()
    {
        var block = NewBlock("SN-003");
        foreach (var n in new[] { 10, 20, 30, 40 })
            RunPassing(block, n);

        var ex = Assert.Throws<DomainException>(() =>
            block.StartOperation(Routing, "OP60", EquipmentFor("OP60"), Operator, At(60)));
        Assert.Contains("OP50", ex.Message);
    }

    [Fact]
    public void Scenario4_History_HasAllOperations_IncludingEachBoltTorque()
    {
        var block = NewBlock("SN-001");
        foreach (var n in AllOps)
            RunPassing(block, n);

        Assert.Equal(18, block.Operations.Count);
        var op70 = block.Operations.Single(o => o.OperationCode == "OP70");
        Assert.Equal(10, op70.Parameters.Count(p => p.Type == ParameterType.BoltTorque));
    }

    // ---------- 记录方式 ----------

    [Fact]
    public void Measurement_WithoutParameters_IsRejected()
    {
        var block = NewBlock("SN-010");
        foreach (var n in new[] { 10, 20, 30, 40, 50 })
            RunPassing(block, n);
        block.StartOperation(Routing, "OP60", EquipmentFor("OP60"), Operator, At(60));

        Assert.Throws<DomainException>(() => block.CompleteOperation(Routing, "OP60", At(60).AddMinutes(1), []));
        Assert.Equal(EngineBlockStatus.InProduction, block.Status);
    }

    [Fact]
    public void ManualJudgment_WithoutResult_IsRejected()
    {
        var block = NewBlock("SN-012");
        foreach (var n in AllOps.Where(n => n < 170))
            RunPassing(block, n);
        block.StartOperation(Routing, "OP170", EquipmentFor("OP170"), Inspector, At(170));

        Assert.Throws<DomainException>(() => block.CompleteOperation(Routing, "OP170", At(170).AddMinutes(1), []));
    }

    [Fact]
    public void ManualJudgment_Ng_HoldsBlock()
    {
        var block = NewBlock("SN-013");
        foreach (var n in AllOps.Where(n => n < 170))
            RunPassing(block, n);
        block.StartOperation(Routing, "OP170", EquipmentFor("OP170"), Inspector, At(170));

        block.CompleteOperation(Routing, "OP170", At(170).AddMinutes(1), [], InspectionResult.NG);

        Assert.Equal(EngineBlockStatus.OnHold, block.Status);
    }

    [Fact]
    public void ManualResult_OnNonManualOperation_IsRejected()
    {
        var block = NewBlock("SN-014");
        block.StartOperation(Routing, "OP10", EquipmentFor("OP10"), Operator, At(10));

        Assert.Throws<DomainException>(() =>
            block.CompleteOperation(Routing, "OP10", At(10).AddMinutes(1), [], InspectionResult.OK));
    }

    // ---------- 报废权限 ----------

    [Fact]
    public void Scrap_ByOperator_IsRejected()
    {
        var block = NewBlock("SN-020");
        foreach (var n in new[] { 10, 20, 30, 40, 50 })
            RunPassing(block, n);
        block.StartOperation(Routing, "OP60", EquipmentFor("OP60"), Operator, At(60));
        block.CompleteOperation(Routing, "OP60", At(60).AddMinutes(1), [Leak(5m)]);

        Assert.Throws<DomainException>(() => block.Scrap(Operator, At(80)));
        Assert.Equal(EngineBlockStatus.OnHold, block.Status);
        Assert.Null(block.ScrappedByEmployeeId);
    }
}
