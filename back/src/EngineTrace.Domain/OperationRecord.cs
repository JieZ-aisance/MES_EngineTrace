namespace EngineTrace.Domain;

// 一块缸体在一道工序上的一次执行记录：开工时创建，完工时补全结果
// 属于 EngineBlock 聚合：只能通过 EngineBlock.StartOperation / CompleteOperation 创建和修改
public class OperationRecord : Entity
{
    // 工序编号，如 "OP60"
    public string OperationCode { get; private set; } = null!;

    // 开工时从工艺路线复制过来：以后路线改了，历史记录仍按当时的方式解释
    public RecordingMode RecordingMode { get; private set; }

    // 引用其他实体只存 Id：Equipment 和 Employee 不归缸体管，不在这里持有对象
    public Guid EquipmentId { get; private set; }
    public Guid EmployeeId { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    private readonly List<ProcessParameter> _parameters = new();
    public IReadOnlyList<ProcessParameter> Parameters => _parameters.AsReadOnly();

    // 完工前为 null
    public InspectionResult? Result { get; private set; }

    public bool IsCompleted => EndedAt is not null;

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private OperationRecord() { }

    // F3：开工。internal：只有 Domain 程序集内的 EngineBlock 能调用
    internal OperationRecord(RoutingOperation operation, Guid equipmentId, Guid employeeId, DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(operation);

        OperationCode = operation.OperationCode;
        RecordingMode = operation.RecordingMode;
        EquipmentId = Error.NotEmpty(equipmentId, nameof(equipmentId));
        EmployeeId = Error.NotEmpty(employeeId, nameof(employeeId));
        StartedAt = startedAt;
    }

    // F4 + F5：完工，上报值按工序的参数规格转成参数并判定，得出工序结果
    // operation：路线里这道工序的定义，参数规格（名称、类型、单位、上下限）以它为准
    // manualResult：只有人工判定工序（OP170）才传，由质检员给出 OK / NG
    internal void Complete(
        RoutingOperation operation,
        DateTimeOffset endedAt,
        IEnumerable<ReportedValue> values,
        InspectionResult? manualResult = null)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(values);
        var reported = values.ToList();

        if (operation.OperationCode != OperationCode)
            throw new ArgumentException($"工序定义 {operation.OperationCode} 和工序记录 {OperationCode} 不一致", nameof(operation));
        if (IsCompleted)
            throw new DomainException($"工序 {OperationCode} 已完工，不能重复完工");
        if (endedAt < StartedAt)
            throw new ValidationException(Error.Kind.InvalidTime, $"完工时间 {endedAt} 不能早于开工时间 {StartedAt}");
        if (manualResult is not null)
            Error.Defined(manualResult.Value, nameof(manualResult));

        EnsureManualResult(manualResult);
        var parameters = MatchSpecs(operation, reported);

        _parameters.AddRange(parameters);
        EndedAt = endedAt;
        Result = Evaluate(manualResult);
    }

    // 人工判定工序必须填 OK / NG，其他工序不能填
    private void EnsureManualResult(InspectionResult? manualResult)
    {
        if (RecordingMode == RecordingMode.ManualJudgment && manualResult is null)
            throw new DomainException($"工序 {OperationCode} 必须由质检员填写 OK / NG");
        if (RecordingMode != RecordingMode.ManualJudgment && manualResult is not null)
            throw new DomainException($"工序 {OperationCode} 不是人工判定工序，不能填写人工判定结果");
    }

    // 上报值和参数规格必须一一对上：
    // - 多报（规格里没有的名称）→ 拒绝：名称写错时如果忽略，这个值会悄悄丢掉
    // - 漏报（规格里有、没上报）→ 拒绝：否则只报合格的几项，工序就会被误判为 OK
    // - 类型不符（该报数值却报了文本，或反过来）→ 拒绝
    // 只记履历、人工判定的工序没有规格，所以任何上报值都算多报
    // 参数按规格的顺序生成，类型、单位、上下限全部取自规格
    private List<ProcessParameter> MatchSpecs(RoutingOperation operation, List<ReportedValue> reported)
    {
        var duplicate = reported.GroupBy(v => v.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new DomainException($"工序 {OperationCode} 的参数 {duplicate.Key} 上报了不止一次");

        var unknown = reported.Where(v => operation.FindParameter(v.Name) is null).Select(v => v.Name).ToList();
        if (unknown.Count > 0)
            throw new DomainException($"工序 {OperationCode} 没有定义参数：{string.Join("、", unknown)}");

        var byName = reported.ToDictionary(v => v.Name);
        var missing = operation.Parameters.Where(s => !byName.ContainsKey(s.Name)).Select(s => s.Name).ToList();
        if (missing.Count > 0)
            throw new DomainException($"工序 {OperationCode} 缺少参数：{string.Join("、", missing)}");

        return operation.Parameters.Select(spec => ToParameter(spec, byName[spec.Name])).ToList();
    }

    private ProcessParameter ToParameter(ParameterSpec spec, ReportedValue value)
    {
        if (spec.Type.IsText())
        {
            if (value.TextValue is null)
                throw new DomainException($"工序 {OperationCode} 的参数 {spec.Name} 应上报文本值");

            return new ProcessParameter(spec.Name, spec.Type, value.TextValue);
        }

        if (value.Value is null)
            throw new DomainException($"工序 {OperationCode} 的参数 {spec.Name} 应上报数值");

        return new ProcessParameter(spec.Name, spec.Type, value.Value.Value, spec.Unit!, spec.LowerLimit, spec.UpperLimit);
    }

    // 任一参数 NG 或人工判定 NG → 工序 NG；
    // 其余情况（全部合格，或只记录不判定的工序）→ OK
    private InspectionResult Evaluate(InspectionResult? manualResult)
    {
        bool anyParameterNg = _parameters.Any(p => p.Result == InspectionResult.NG);

        if (anyParameterNg || manualResult == InspectionResult.NG)
            return InspectionResult.NG;

        return InspectionResult.OK;
    }

    // "op60 " 和 "OP60" 视为同一道工序
    internal static string NormalizeCode(string operationCode) => operationCode.Trim().ToUpperInvariant();
}
