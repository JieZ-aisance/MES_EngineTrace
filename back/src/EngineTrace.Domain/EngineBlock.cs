namespace EngineTrace.Domain;

public class EngineBlock : Entity
{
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
        SerialNumber = Guard.NotEmpty(serialNumber, nameof(serialNumber));
        CastingBatchNumber = Guard.NotEmpty(castingBatchNumber, nameof(castingBatchNumber));
        WorkOrderId = Guard.NotEmpty(workOrderId, nameof(workOrderId));
        RoutingId = Guard.NotEmpty(routingId, nameof(routingId));
        Status = EngineBlockStatus.InProduction;
    }

    // F3：只有生产中、且没有未完工工序的缸体才能开工
    public bool CanStartOperation =>
        Status == EngineBlockStatus.InProduction && !_operations.Any(o => !o.IsCompleted);

    // F3：开工。校验：状态正常、工序在路线内、没做过、上一道工序已合格完成（防跳序）
    public OperationRecord StartOperation(
        Routing routing, string operationCode, Guid equipmentId, Guid employeeId, DateTimeOffset startedAt)
    {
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

        var record = new OperationRecord(operation, equipmentId, employeeId, startedAt);
        _operations.Add(record);
        return record;
    }

    // F4 + F5 + F6：完工，上报参数；工序 NG 时缸体自动挂起
    public void CompleteOperation(
        string operationCode,
        DateTimeOffset endedAt,
        IEnumerable<ProcessParameter> parameters,
        InspectionResult? manualResult = null)
    {
        EnsureStatus(EngineBlockStatus.InProduction, "完工");

        var code = OperationRecord.NormalizeCode(operationCode);
        var record = _operations.FirstOrDefault(o => o.OperationCode == code && !o.IsCompleted)
            ?? throw new DomainException(
                $"缸体 {SerialNumber} 没有正在进行的工序 {code}");

        record.Complete(endedAt, parameters, manualResult);

        if (record.Result == InspectionResult.NG)
            Hold();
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

        RackNumber = Guard.NotEmpty(rackNumber, nameof(rackNumber));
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
