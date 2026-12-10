using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Persistence.Tests;

// 测试之间不清表：每个测试用带随机后缀的编号，互不冲突
[Collection(DatabaseCollection.Name)]
public class PersistenceTests(DatabaseFixture fixture)
{
    // 故意用 +02:00 的本地时间，验证存库时会转成 UTC 而不报错
    private static readonly DateTimeOffset T0 = new(2026, 11, 29, 10, 0, 0, TimeSpan.FromHours(2));

    private sealed record Seed(Routing Routing, WorkOrder WorkOrder, Equipment Equipment, Employee Operator, Employee Inspector);

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    // 一条 3 道工序的小路线 + 工单 + 设备 + 人员，存进数据库
    private Seed SaveSeed(int plannedQuantity = 10)
    {
        // 故意乱序传入，验证读回来后仍按顺序号排序
        var routing = new Routing(Unique("RT"), "测试路线", new[]
        {
            new RoutingOperation(130, "OP130", "珩磨 + 分级", RecordingMode.ParameterRecording,
                [new ParameterSpec("缸孔 1 等级", ParameterType.BoreGrade), new ParameterSpec("缸孔 2 等级", ParameterType.BoreGrade)]),
            new RoutingOperation(10, "OP10", "粗铣 + 打码", RecordingMode.HistoryOnly),
            new RoutingOperation(60, "OP60", "中间试漏", RecordingMode.Measurement,
                [new ParameterSpec("油道泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 2.0m)]),
        });
        var workOrder = new WorkOrder(Unique("WO"), "HR10", plannedQuantity, routing.Id);
        var equipment = new Equipment(Unique("EQ"), "测试设备", EquipmentType.LeakTester);
        var op = new Employee(Unique("E"), "三", "张", EmployeeRole.Operator);
        var inspector = new Employee(Unique("Q"), "四", "李", EmployeeRole.Inspector);

        using var db = fixture.CreateContext();
        db.AddRange(routing, workOrder, equipment, op, inspector);
        db.SaveChanges();

        return new Seed(routing, workOrder, equipment, op, inspector);
    }

    private EngineBlock LoadBlock(string sn)
    {
        using var db = fixture.CreateContext();
        return db.EngineBlocks.Single(b => b.SerialNumber == sn);
    }

    [Fact]
    public void EngineBlock_WithFullHistory_RoundTrips()
    {
        var s = SaveSeed();
        var sn = Unique("SN");

        using (var db = fixture.CreateContext())
        {
            var workOrder = db.WorkOrders.Single(w => w.Id == s.WorkOrder.Id);
            var block = workOrder.CreateEngineBlock(sn, "CAST-01");

            block.StartOperation(s.Routing, "OP10", s.Equipment.Id, s.Operator, T0);
            block.CompleteOperation(s.Routing, "OP10", T0.AddMinutes(5), []);

            block.StartOperation(s.Routing, "OP60", s.Equipment.Id, s.Operator, T0.AddMinutes(10));
            block.CompleteOperation(s.Routing, "OP60", T0.AddMinutes(12),
                [new ReportedValue("油道泄漏", 1.234567m)]);

            block.StartOperation(s.Routing, "OP130", s.Equipment.Id, s.Operator, T0.AddMinutes(20));
            block.CompleteOperation(s.Routing, "OP130", T0.AddMinutes(25),
            [
                new ReportedValue("缸孔 1 等级", textValue: "A"),
                new ReportedValue("缸孔 2 等级", textValue: "B"),
            ]);

            db.EngineBlocks.Add(block);
            db.SaveChanges();
        }

        var loaded = LoadBlock(sn);

        Assert.Equal(s.WorkOrder.Id, loaded.WorkOrderId);
        Assert.Equal(EngineBlockStatus.InProduction, loaded.Status);
        Assert.Equal(3, loaded.Operations.Count);

        var op60 = loaded.Operations.Single(o => o.OperationCode == "OP60");
        Assert.Equal(RecordingMode.Measurement, op60.RecordingMode);
        Assert.Equal(T0.AddMinutes(10), op60.StartedAt);   // 同一时刻，只是读回来是 UTC 表示
        Assert.Equal(InspectionResult.OK, op60.Result);
        var leak = Assert.Single(op60.Parameters);
        Assert.Equal(1.234567m, leak.Value);               // decimal 精度没丢
        Assert.Equal(2.0m, leak.UpperLimit);

        var grades = loaded.Operations.Single(o => o.OperationCode == "OP130").Parameters;
        Assert.Equal(["A", "B"], grades.Select(p => p.TextValue).Order());
        Assert.All(grades, p => Assert.Null(p.Value));
    }

    [Fact]
    public void AddingOperation_ToBlockLoadedFromDatabase_IsInserted()
    {
        var s = SaveSeed();
        var sn = Unique("SN");

        using (var db = fixture.CreateContext())
        {
            var block = db.WorkOrders.Single(w => w.Id == s.WorkOrder.Id).CreateEngineBlock(sn, "CAST-01");
            db.EngineBlocks.Add(block);
            db.SaveChanges();
        }

        // 另一个请求：读出缸体，开工完工一道工序，再保存
        using (var db = fixture.CreateContext())
        {
            var routing = db.Routings.Single(r => r.Id == s.Routing.Id);
            var block = db.EngineBlocks.Single(b => b.SerialNumber == sn);

            block.StartOperation(routing, "OP10", s.Equipment.Id, s.Operator, T0);
            block.CompleteOperation(routing, "OP10", T0.AddMinutes(1), []);
            db.SaveChanges();
        }

        var loaded = LoadBlock(sn);
        Assert.Equal(InspectionResult.OK, Assert.Single(loaded.Operations).Result);
    }

    [Fact]
    public void Routing_LoadedFromDatabase_KeepsOrderAndPreventsSkipping()
    {
        var s = SaveSeed();

        using var db = fixture.CreateContext();
        var routing = db.Routings.Single(r => r.Id == s.Routing.Id);

        Assert.Equal(["OP10", "OP60", "OP130"], routing.Operations.Select(o => o.OperationCode));
        Assert.Equal("OP60", routing.GetPrevious("OP130")!.OperationCode);
        Assert.Equal(RecordingMode.Measurement, routing.Find("OP60")!.RecordingMode);

        // 参数规格随路线一起存取（嵌套的从属类型）
        var leak = Assert.Single(routing.Find("OP60")!.Parameters);
        Assert.Equal(("油道泄漏", 1, ParameterType.LeakRate, "cc/min", (decimal?)null, (decimal?)2.0m),
            (leak.Name, leak.Position, leak.Type, leak.Unit, leak.LowerLimit, leak.UpperLimit));
        // 读回来按配置时的顺序排列（Position 1、2…）
        Assert.Equal([1, 2], routing.Find("OP130")!.Parameters.Select(p => p.Position));
        Assert.Empty(routing.Find("OP10")!.Parameters);
    }

    [Fact]
    public void ScrappedBlock_KeepsWhoAndWhen()
    {
        var s = SaveSeed();
        var sn = Unique("SN");

        using (var db = fixture.CreateContext())
        {
            var block = db.WorkOrders.Single(w => w.Id == s.WorkOrder.Id).CreateEngineBlock(sn, "CAST-01");
            block.StartOperation(s.Routing, "OP10", s.Equipment.Id, s.Operator, T0);
            block.CompleteOperation(s.Routing, "OP10", T0.AddMinutes(1), []);
            block.StartOperation(s.Routing, "OP60", s.Equipment.Id, s.Operator, T0.AddMinutes(2));
            block.CompleteOperation(s.Routing, "OP60", T0.AddMinutes(3),
                [new ReportedValue("油道泄漏", 3.2m)]);
            block.Scrap(s.Inspector, T0.AddMinutes(10));

            db.EngineBlocks.Add(block);
            db.SaveChanges();
        }

        var loaded = LoadBlock(sn);
        Assert.Equal(EngineBlockStatus.Scrapped, loaded.Status);
        Assert.Equal(s.Inspector.Id, loaded.ScrappedByEmployeeId);
        Assert.Equal(T0.AddMinutes(10), loaded.ScrappedAt);
    }

    [Fact]
    public void DuplicateSerialNumber_AcrossWorkOrders_IsRejectedByDatabase()
    {
        var s1 = SaveSeed();
        var s2 = SaveSeed();
        var sn = Unique("SN");

        using (var db = fixture.CreateContext())
        {
            db.EngineBlocks.Add(db.WorkOrders.Single(w => w.Id == s1.WorkOrder.Id).CreateEngineBlock(sn, "CAST-01"));
            db.SaveChanges();
        }

        using (var db = fixture.CreateContext())
        {
            db.EngineBlocks.Add(db.WorkOrders.Single(w => w.Id == s2.WorkOrder.Id).CreateEngineBlock(sn, "CAST-02"));
            Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        }
    }

    [Fact]
    public void ConcurrentSnGeneration_OnSameWorkOrder_SecondSaveFails()
    {
        var s = SaveSeed(plannedQuantity: 1);

        // 两个工位同时读到"还剩 1 个名额"
        using var db1 = fixture.CreateContext();
        using var db2 = fixture.CreateContext();
        var wo1 = db1.WorkOrders.Single(w => w.Id == s.WorkOrder.Id);
        var wo2 = db2.WorkOrders.Single(w => w.Id == s.WorkOrder.Id);

        db1.EngineBlocks.Add(wo1.CreateEngineBlock(Unique("SN"), "CAST-01"));
        db2.EngineBlocks.Add(wo2.CreateEngineBlock(Unique("SN"), "CAST-01"));

        db1.SaveChanges();
        Assert.Throws<DbUpdateConcurrencyException>(() => db2.SaveChanges());

        using var check = fixture.CreateContext();
        Assert.Equal(1, check.WorkOrders.Single(w => w.Id == s.WorkOrder.Id).ReleasedQuantity);
        Assert.Equal(1, check.EngineBlocks.Count(b => b.WorkOrderId == s.WorkOrder.Id));
    }
}
