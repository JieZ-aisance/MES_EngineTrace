using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Persistence.Seed;

// 开发和演示用的种子数据：只在 Development 环境、API 启动时执行
//
// 只种"主数据"（工艺路线、设备、人员、工单），不种缸体和工序记录：
// 那些是生产过程中产生的业务数据，要通过接口调用产生，正好用来手动测试用例
//
// 全部通过领域对象的构造函数创建，不写 SQL：数据写错（如工序编号重复）会直接报错，和正式业务走同一套规则
// 自动化测试不依赖这里的数据，测试自己准备数据
public static class DevDataSeeder
{
    public const string RoutingCode = "EB-HR10-V1";
    public const string WorkOrderNumber = "WO-20261129-001";

    public static async Task SeedAsync(EngineTraceDbContext db, CancellationToken ct = default)
    {
        // 可重复执行：已经有工艺路线就说明种过了，跳过。重启 API 不会重复插入
        if (await db.Routings.AnyAsync(ct))
            return;

        var routing = CreateRouting();
        db.Routings.Add(routing);
        db.Equipment.AddRange(CreateEquipment());
        db.Employees.AddRange(CreateEmployees());
        db.WorkOrders.Add(new WorkOrder(WorkOrderNumber, "HR10", plannedQuantity: 10, routing.Id));

        // 一次保存，在同一个事务里：要么全部写入，要么一条都不写，不会只种了一半
        await db.SaveChangesAsync(ct);
    }

    // HR10：4 缸，5 个主轴承盖 × 2 颗螺栓 = 10 颗
    private const int CylinderCount = 4;
    private const int MainBearingBoltCount = 10;

    // 工艺路线 OP10–OP180，设备类型和记录方式见 docs/DomainAnalysis.md 的 EquipmentType、RecordingMode 表
    // 参数规格（上报哪些参数、单位、合格范围）是工艺主数据，设备只报名称和值；数值是演示用的假设值
    private static Routing CreateRouting() => new(RoutingCode, "HR10 缸体机加工线", new[]
    {
        Op(10,  "定基准、粗铣底面和止推面，生成 SN 并激光打码", EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(20,  "粗加工前端面、顶面，粗镗缸孔",                 EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(30,  "粗加工后端面和水道",                           EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(40,  "钻孔攻丝：轴承盖螺栓孔、油道孔",               EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(50,  "中间清洗",                                     EquipmentType.Washer, RecordingMode.ParameterRecording,
        [
            new("清洗液温度", ParameterType.Temperature, "°C"),
            new("清洗压力", ParameterType.Pressure, "bar"),
        ]),
        Op(60,  "中间试漏",                                     EquipmentType.LeakTester, RecordingMode.Measurement,
        [
            new("油道泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 2.0m),
            new("水道泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 2.0m),
        ]),
        Op(70,  "装主轴承盖，多轴拧紧",                         EquipmentType.TighteningMachine, RecordingMode.Measurement,
            Enumerable.Range(1, MainBearingBoltCount).SelectMany(i => new ParameterSpec[]
            {
                new($"螺栓 {i} 扭矩", ParameterType.BoltTorque, "N·m", 50m, 55m),
                new($"螺栓 {i} 角度", ParameterType.BoltAngle, "°", 85m, 95m),
            })),
        Op(80,  "缸孔粗化",                                     EquipmentType.RougheningMachine, RecordingMode.HistoryOnly),
        Op(90,  "预热、缸孔喷涂、冷却",                         EquipmentType.CoatingMachine, RecordingMode.ParameterRecording,
        [
            new("预热温度", ParameterType.Temperature, "°C"),
            new("喷涂时间", ParameterType.Duration, "s"),
        ]),
        Op(100, "精铣顶面，缸孔上沿倒角",                       EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(110, "精加工曲轴孔、油封孔、止推面",                 EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(120, "精镗缸孔",                                     EquipmentType.MachiningCenter, RecordingMode.HistoryOnly),
        Op(130, "珩磨、分级",                                   EquipmentType.HoningMachine, RecordingMode.ParameterRecording,
            Enumerable.Range(1, CylinderCount)
                .Select(i => new ParameterSpec($"缸孔 {i} 等级", ParameterType.BoreGrade))),
        Op(140, "最终清洗",                                     EquipmentType.Washer, RecordingMode.HistoryOnly),
        Op(150, "测量：曲轴孔、缸孔、缸孔气孔",                 EquipmentType.MeasuringStation, RecordingMode.Measurement,
            Enumerable.Range(1, CylinderCount)
                .Select(i => new ParameterSpec($"缸孔 {i} 直径", ParameterType.Dimension, "mm", 79.990m, 80.010m))
                .Append(new ParameterSpec("曲轴孔直径", ParameterType.Dimension, "mm", 61.995m, 62.008m))),
        Op(160, "装堵塞、最终试漏",                             EquipmentType.LeakTester, RecordingMode.Measurement,
        [
            new("最终泄漏", ParameterType.LeakRate, "cc/min", upperLimit: 1.0m),
        ]),
        Op(170, "裂纹检测、最终目视检查",                       EquipmentType.InspectionStation, RecordingMode.ManualJudgment),
        Op(180, "放行，交付装配",                               EquipmentType.ScanStation, RecordingMode.HistoryOnly),
    });

    // 顺序号和工序编号用同一个数字：OP60 的顺序号就是 60
    private static RoutingOperation Op(
        int number, string name, EquipmentType equipmentType, RecordingMode mode,
        IEnumerable<ParameterSpec>? parameters = null) =>
        new(number, $"OP{number}", name, equipmentType, mode, parameters);

    // 每道工序一台主设备，类型见 docs/DomainAnalysis.md 的 EquipmentType 表
    // 编号规则：类型缩写-工序号，如 LT-60 = OP60 的试漏机
    private static IEnumerable<Equipment> CreateEquipment() => new[]
    {
        new Equipment("MC-10",  "OP10 加工中心（含激光打码）", EquipmentType.MachiningCenter),
        new Equipment("MC-20",  "OP20 加工中心",               EquipmentType.MachiningCenter),
        new Equipment("MC-30",  "OP30 加工中心",               EquipmentType.MachiningCenter),
        new Equipment("MC-40",  "OP40 加工中心",               EquipmentType.MachiningCenter),
        new Equipment("WS-50",  "OP50 中间清洗机",             EquipmentType.Washer),
        new Equipment("LT-60",  "OP60 中间试漏机",             EquipmentType.LeakTester),
        new Equipment("TM-70",  "OP70 多轴拧紧机",             EquipmentType.TighteningMachine),
        new Equipment("RG-80",  "OP80 缸孔粗化专机",           EquipmentType.RougheningMachine),
        new Equipment("CT-90",  "OP90 缸孔喷涂设备",           EquipmentType.CoatingMachine),
        new Equipment("MC-100", "OP100 加工中心",              EquipmentType.MachiningCenter),
        new Equipment("MC-110", "OP110 加工中心",              EquipmentType.MachiningCenter),
        new Equipment("MC-120", "OP120 精镗加工中心",          EquipmentType.MachiningCenter),
        new Equipment("HN-130", "OP130 珩磨机",                EquipmentType.HoningMachine),
        new Equipment("WS-140", "OP140 最终清洗机",            EquipmentType.Washer),
        new Equipment("MS-150", "OP150 自动测量站",            EquipmentType.MeasuringStation),
        new Equipment("LT-160", "OP160 最终试漏机（含压装）",  EquipmentType.LeakTester),
        new Equipment("IS-170", "OP170 检验台",                EquipmentType.InspectionStation),
        new Equipment("SC-180", "OP180 最终扫码站",            EquipmentType.ScanStation),
    };

    // 每个角色至少一人；姓名是虚构的
    private static IEnumerable<Employee> CreateEmployees() => new[]
    {
        new Employee("E1001", "Lucas", "Martin",  EmployeeRole.Operator),
        new Employee("E1002", "Emma",  "Bernard", EmployeeRole.Operator),
        new Employee("E2001", "Chloé", "Dubois",  EmployeeRole.Inspector),
        new Employee("E3001", "Hugo",  "Thomas",  EmployeeRole.PatrolInspector),
        new Employee("E4001", "Léa",   "Petit",   EmployeeRole.ProcessEngineer),
    };
}
