namespace EngineTrace.Domain;

public class EngineBlock : Entity
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int SerialNumberMaxLength = 50;
    public const int CastingBatchNumberMaxLength = 50;
    public const int RackNumberMaxLength = 50;

    // SN：OP10 激光打码生成，业务上的唯一标识，一旦生成不可修改
    public string SerialNumber { get; private set; } = null!;

    // 毛坯浇铸批次号：OP10 与 SN 绑定，追溯起点
    public string CastingBatchNumber { get; private set; } = null!;

    // 所属工单
    public Guid WorkOrderId { get; private set; }

    // 这块缸体走的工艺路线（从工单复制）：开工、放行时传入的 Routing 必须是它
    public Guid RoutingId { get; private set; }

    public EngineBlockStatus Status { get; private set; }

    // 料架号：OP180 放行时记录，放行前为 null
    public string? RackNumber { get; private set; }

    // 报废处置：谁、什么时候判的报废，未报废时为 null（追溯用）
    public Guid? ScrappedByEmployeeId { get; private set; }
    public DateTimeOffset? ScrappedAt { get; private set; }

    // 工序履历：只能通过 StartOperation / CompleteOperation 修改，外部只读（F9 查询用）
    private readonly List<OperationRecord> _operations = new();
    public IReadOnlyList<OperationRecord> Operations => _operations.AsReadOnly();

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    //EF 读库时先用无参构造函数创建空对象，再填入各列的值。它通过反射调用，所以 private 也没关系。
    private EngineBlock() { }

    // F2：OP10 生成 SN，绑定毛坯批次
    // internal：只能通过 WorkOrder.CreateEngineBlock 生成，保证计划数量的检查不被绕过
    //internal表示只有一个程序集里的代码能用，一个csproj通常表示一个程序集
    //注意默认值因位置而异：类的成员（构造函数、方法、字段）不写是 private；顶层类不写是 internal。
    internal EngineBlock(string serialNumber, string castingBatchNumber, Guid workOrderId, Guid routingId)
    {
        SerialNumber = Error.NotEmpty(serialNumber, SerialNumberMaxLength, nameof(serialNumber));
        CastingBatchNumber = Error.NotEmpty(castingBatchNumber, CastingBatchNumberMaxLength, nameof(castingBatchNumber));
        WorkOrderId = Error.NotEmpty(workOrderId, nameof(workOrderId));
        RoutingId = Error.NotEmpty(routingId, nameof(routingId));
        Status = EngineBlockStatus.InProduction;
    }

    // F3：只有生产中、且没有未完工工序的缸体才能开工
    public bool CanStartOperation =>
        Status == EngineBlockStatus.InProduction && !_operations.Any(o => !o.IsCompleted);

    // F3：开工。校验：状态正常、工序在路线内、没做过、上一道工序已合格完成（防跳序）、
    // 设备类型和工序要求一致、人工判定工序只能由质检员开工
    // 传入 Equipment、Employee 而不是 Id：要看设备类型、人员角色才能判断（和 Scrap 一样）
    public OperationRecord StartOperation(
        Routing routing, string operationCode, Equipment equipment, Employee employee, DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(employee);
        EnsureStatus(EngineBlockStatus.InProduction, "开工");
        EnsureRouting(routing);

        var operation = routing.Find(operationCode)
            ?? throw new DomainException(
                $"工艺路线 {routing.Code} 中没有工序 {OperationRecord.NormalizeCode(operationCode)}");

        var inProgress = _operations.FirstOrDefault(o => !o.IsCompleted);
        if (inProgress is not null)
            throw new DomainException(
                $"缸体 {SerialNumber} 的工序 {inProgress.OperationCode} 尚未完工，不能开工新工序");

        // Phase 1 不支持返修，同一道工序只能做一次
        if (_operations.Any(o => o.OperationCode == operation.OperationCode))
            throw new DomainException(
                $"缸体 {SerialNumber} 已经做过工序 {operation.OperationCode}");

        var previous = routing.GetPrevious(operation.OperationCode);
        if (previous is not null && !IsPassed(previous.OperationCode))
            throw new DomainException(
                $"缸体 {SerialNumber} 的上一道工序 {previous.OperationCode} 未合格完成，不能跳序开工");

        // R19：开工时间不能早于上一道工序的完工时间。完工时间由设备上报，时钟不准或报错会让履历的先后顺序颠倒
        var lastEndedAt = _operations.Max(o => o.EndedAt);
        if (lastEndedAt is not null && startedAt < lastEndedAt)
            throw new ValidationException(Error.Kind.InvalidTime,
                $"开工时间 {startedAt} 不能早于上一道工序的完工时间 {lastEndedAt}");

        // R18：设备类型必须和路线要求的一致。否则履历里记下的设备是错的，F9 追溯"在什么设备上做的"就不可信
        if (equipment.Type != operation.EquipmentType)
            throw new DomainException(
                $"工序 {operation.OperationCode} 要在 {operation.EquipmentType} 上做，设备 {equipment.Code} 的类型是 {equipment.Type}");

        // 人工判定工序（OP170）的 OK / NG 由开工人给出，所以开工时就要求是质检员
        // 工序记录里存的开工人，就是"谁判的"，追溯时可以查到
        if (operation.RecordingMode == RecordingMode.ManualJudgment && !employee.CanPerformManualJudgment)
            throw new DomainException(
                $"工序 {operation.OperationCode} 是人工判定工序，{employee.EmployeeNumber} 的角色是 {employee.Role}，只有质检员能开工");

        var record = new OperationRecord(operation, equipment.Id, employee.Id, startedAt);
        _operations.Add(record);
        return record;
    }

    // F4 + F5 + F6：完工，上报值按路线上的参数规格判定；工序 NG 时缸体自动挂起
    // 传入 routing：上报哪些参数、单位、上下限都以路线里的规格为准，不信任设备
    // 返回完工的工序记录（调用方要把结果告诉设备）
    public OperationRecord CompleteOperation(
        Routing routing,
        string operationCode,
        DateTimeOffset endedAt,
        IEnumerable<ReportedValue> values,
        InspectionResult? manualResult = null)
    {
        EnsureStatus(EngineBlockStatus.InProduction, "完工");
        EnsureRouting(routing);

        var code = OperationRecord.NormalizeCode(operationCode);
        var record = _operations.FirstOrDefault(o => o.OperationCode == code && !o.IsCompleted)
            ?? throw new DomainException(
                $"缸体 {SerialNumber} 没有正在进行的工序 {code}");

        // 开工时已检查过工序在路线内；路线发布后不修改（改公差要发新版本），这里一定找得到
        var operation = routing.Find(code)
            ?? throw new DomainException($"工艺路线 {routing.Code} 中没有工序 {code}");

        record.Complete(operation, endedAt, values, manualResult);

        if (record.Result == InspectionResult.NG)
            Hold();

        return record;
    }

    // F6：任一检验项 NG → 挂起
    public void Hold()
    {
        EnsureStatus(EngineBlockStatus.InProduction, "挂起");
        Status = EngineBlockStatus.OnHold;
    }

    // F7：质检员处置挂起件，Phase 1 只支持报废；记录处置人和时间
    public void Scrap(Employee inspector, DateTimeOffset scrappedAt)
    {
        ArgumentNullException.ThrowIfNull(inspector);
        EnsureStatus(EngineBlockStatus.OnHold, "报废");

        if (!inspector.CanDisposeHeldBlock)
            throw new DomainException(
                $"{inspector.EmployeeNumber} 的角色是 {inspector.Role}，只有质检员能判定报废");

        ScrappedByEmployeeId = inspector.Id;
        ScrappedAt = scrappedAt;
        Status = EngineBlockStatus.Scrapped;
    }

    // F8：放行，记录料架号。路线上全部工序（含 OP180 扫码）都合格完成才能放行
    public void Release(Routing routing, string rackNumber)
    {
        EnsureStatus(EngineBlockStatus.InProduction, "放行");
        EnsureRouting(routing);

        var notPassed = routing.Operations.FirstOrDefault(o => !IsPassed(o.OperationCode));
        if (notPassed is not null)
            throw new DomainException(
                $"缸体 {SerialNumber} 的工序 {notPassed.OperationCode} 未合格完成，不能放行");

        RackNumber = Error.NotEmpty(rackNumber, RackNumberMaxLength, nameof(rackNumber));
        Status = EngineBlockStatus.ReadyForAssembly;
    }

    private bool IsPassed(string operationCode) =>
        _operations.Any(o => o.OperationCode == operationCode && o.Result == InspectionResult.OK);

    private void EnsureRouting(Routing routing)
    {
        ArgumentNullException.ThrowIfNull(routing);

        if (routing.Id != RoutingId)
            throw new DomainException($"缸体 {SerialNumber} 不走工艺路线 {routing.Code}");
    }

    private void EnsureStatus(EngineBlockStatus expected, string action)
    {
        if (Status != expected)
            throw new DomainException(
                $"缸体 {SerialNumber} 当前状态为 {Status}，不能{action}（要求状态：{expected}）");
    }
}
