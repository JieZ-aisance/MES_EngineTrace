using EngineTrace.Application.Common;
using EngineTrace.Application.EngineBlocks.CompleteOperation;
using EngineTrace.Domain;
// 和 Domain 里的枚举同名：Handler 的命令和返回结果用的是 Application 的枚举，用别名区分
using Contracts = EngineTrace.Application.Contracts;

namespace EngineTrace.Application.Tests;

// 测试之间不清表：每个测试用带随机后缀的编号，互不冲突
[Collection(DatabaseCollection.Name)]
public class CompleteOperationHandlerTests(DatabaseFixture fixture)
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 8, 0, 0, TimeSpan.FromHours(1));
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    // 准备一块缸体，并让它在 operationCode 这道工序上处于"已开工、未完工"
    // 路线：OP10 只记履历 → OP60 测量值判定 → OP130 工艺参数 → OP170 人工判定
    private string StartedBlock(string operationCode)
    {
        var routing = new Routing(Unique("RT"), "测试路线", new[]
        {
            new RoutingOperation(10, "OP10", "粗铣 + 打码", EquipmentType.LeakTester, RecordingMode.HistoryOnly),
            new RoutingOperation(60, "OP60", "中间试漏", EquipmentType.LeakTester, RecordingMode.Measurement,
                [new ParameterSpec("油道泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 2.0m)]),
            new RoutingOperation(130, "OP130", "珩磨 + 分级", EquipmentType.LeakTester, RecordingMode.ParameterRecording,
                [new ParameterSpec("缸孔 1 等级", ParameterType.BoreGrade)]),
            new RoutingOperation(170, "OP170", "目视检查", EquipmentType.LeakTester, RecordingMode.ManualJudgment),
        });
        var workOrder = new WorkOrder(Unique("WO"), "HR10", 10, routing.Id);
        // 测试路线的工序都要求试漏机（R18），所以只准备这一台设备
        var equipment = new Equipment(Unique("EQ"), "测试设备", EquipmentType.LeakTester);
        var op = new Employee(Unique("E"), "三", "张", EmployeeRole.Operator);
        var inspector = new Employee(Unique("Q"), "四", "李", EmployeeRole.Inspector);

        var sn = Unique("SN");
        var block = workOrder.CreateEngineBlock(sn, "CAST-01");

        // 把目标工序之前的工序都合格做完，再开工目标工序
        var t = T0;
        foreach (var o in routing.Operations)
        {
            block.StartOperation(routing, o.OperationCode, equipment,
                o.RecordingMode == RecordingMode.ManualJudgment ? inspector : op, t);
            if (o.OperationCode == operationCode)
                break;

            block.CompleteOperation(routing, o.OperationCode, t.AddMinutes(1), PassingValues(o.RecordingMode),
                o.RecordingMode == RecordingMode.ManualJudgment ? InspectionResult.OK : null);
            t = t.AddMinutes(5);
        }

        using var db = fixture.CreateContext();
        db.AddRange(routing, workOrder, equipment, op, inspector, block);
        db.SaveChanges();
        return sn;
    }

    private static ReportedValue[] PassingValues(RecordingMode mode) => mode switch
    {
        RecordingMode.Measurement => [new("油道泄漏", 1m)],
        RecordingMode.ParameterRecording => [new("缸孔 1 等级", textValue: "A")],
        _ => [],
    };

    private async Task<CompleteOperationResult> Handle(CompleteOperationCommand command)
    {
        await using var db = fixture.CreateContext();
        return await new CompleteOperationHandler(db, new FixedTimeProvider(Now)).HandleAsync(command);
    }

    private EngineBlock Load(string sn)
    {
        using var db = fixture.CreateContext();
        return db.EngineBlocks.Single(b => b.SerialNumber == sn);
    }

    // 设备只报名称和值，上限 2.0 来自路线里的参数规格
    private static ParameterInput Leak(decimal value) => new("油道泄漏", Value: value);

    [Fact]
    public async Task MeasurementWithinLimits_IsOk_AndSaved()
    {
        var sn = StartedBlock("OP60");
        var endedAt = T0.AddHours(1);

        var result = await Handle(new CompleteOperationCommand(sn, " op60 ", endedAt, [Leak(1.5m)], null));

        Assert.Equal(Contracts.InspectionResult.OK, result.Result);
        Assert.Equal(Contracts.EngineBlockStatus.InProduction, result.BlockStatus);

        var op60 = Load(sn).Operations.Single(o => o.OperationCode == "OP60");
        Assert.Equal(result.OperationRecordId, op60.Id);
        Assert.Equal(endedAt, op60.EndedAt);
        var p = Assert.Single(op60.Parameters);
        Assert.Equal(1.5m, p.Value);
        Assert.Equal(InspectionResult.OK, p.Result);
    }

    // F6：质量门禁，NG → 缸体自动挂起，并且挂起状态存进了数据库
    [Fact]
    public async Task MeasurementOutOfLimits_IsNg_AndBlockOnHold()
    {
        var sn = StartedBlock("OP60");

        var result = await Handle(new CompleteOperationCommand(sn, "OP60", null, [Leak(3.2m)], null));

        Assert.Equal(Contracts.InspectionResult.NG, result.Result);
        Assert.Equal(Contracts.EngineBlockStatus.OnHold, result.BlockStatus);
        Assert.Equal(EngineBlockStatus.OnHold, Load(sn).Status);
    }

    [Fact]
    public async Task NoEndedAt_UsesServerTime()
    {
        var sn = StartedBlock("OP10");

        await Handle(new CompleteOperationCommand(sn, "OP10", null, null, null));

        Assert.Equal(Now, Load(sn).Operations.Single(o => o.OperationCode == "OP10").EndedAt);
    }

    [Fact]
    public async Task TextParameter_IsRecorded()
    {
        var sn = StartedBlock("OP130");

        var result = await Handle(new CompleteOperationCommand(sn, "OP130", null,
            [new ParameterInput("缸孔 1 等级", TextValue: "b")], null));

        Assert.Equal(Contracts.InspectionResult.OK, result.Result);
        var p = Assert.Single(Load(sn).Operations.Single(o => o.OperationCode == "OP130").Parameters);
        Assert.Equal("B", p.TextValue);
    }

    [Fact]
    public async Task ManualJudgmentNg_PutsBlockOnHold()
    {
        var sn = StartedBlock("OP170");

        var result = await Handle(new CompleteOperationCommand(sn, "OP170", null, null, Contracts.InspectionResult.NG));

        Assert.Equal(Contracts.InspectionResult.NG, result.Result);
        Assert.Equal(EngineBlockStatus.OnHold, Load(sn).Status);
    }

    [Fact]
    public async Task UnknownSerialNumber_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handle(new CompleteOperationCommand("SN-NOPE", "OP10", null, null, null)));
    }

    // 领域规则拒绝 → DomainException（Api 转成 422），并且什么都没保存
    [Fact]
    public async Task MeasurementWithoutValues_ThrowsDomainException_AndNothingSaved()
    {
        var sn = StartedBlock("OP60");

        await Assert.ThrowsAsync<DomainException>(() =>
            Handle(new CompleteOperationCommand(sn, "OP60", null, [], null)));

        Assert.False(Load(sn).Operations.Single(o => o.OperationCode == "OP60").IsCompleted);
    }

    [Fact]
    public async Task OperationNotStarted_ThrowsDomainException()
    {
        var sn = StartedBlock("OP10");

        await Assert.ThrowsAsync<DomainException>(() =>
            Handle(new CompleteOperationCommand(sn, "OP60", null, [Leak(1m)], null)));
    }

    public static TheoryData<ParameterInput> MalformedParameters => new()
    {
        // 名称为空
        new ParameterInput(" ", Value: 1m),
        // 既没有数值也没有文本
        new ParameterInput("油道泄漏"),
        // 数值和文本都填了
        new ParameterInput("油道泄漏", Value: 1m, TextValue: "A"),
    };

    // 上报格式错误 → ValidationException（Api 转成 400）
    [Theory]
    [MemberData(nameof(MalformedParameters))]
    public async Task MalformedParameter_ThrowsValidationException(ParameterInput parameter)
    {
        var sn = StartedBlock("OP60");

        await Assert.ThrowsAsync<ValidationException>(() =>
            Handle(new CompleteOperationCommand(sn, "OP60", null, [parameter], null)));
    }
}
