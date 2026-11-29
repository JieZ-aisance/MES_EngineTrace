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
        EquipmentId = Guard.NotEmpty(equipmentId, nameof(equipmentId));
        EmployeeId = Guard.NotEmpty(employeeId, nameof(employeeId));
        StartedAt = startedAt;
    }

    // F4 + F5：完工，上报参数，得出工序结果
    // manualResult：只有人工判定工序（OP170）才传，由质检员给出 OK / NG
    internal void Complete(
        DateTimeOffset endedAt,
        IEnumerable<ProcessParameter> parameters,
        InspectionResult? manualResult = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var reported = parameters.ToList();

        if (IsCompleted)
            throw new DomainException($"工序 {OperationCode} 已完工，不能重复完工");
        if (endedAt < StartedAt)
            throw new ArgumentException($"完工时间 {endedAt} 不能早于开工时间 {StartedAt}", nameof(endedAt));
        if (manualResult is not null)
            Guard.Defined(manualResult.Value, nameof(manualResult));

        EnsureMatchesRecordingMode(reported, manualResult);

        _parameters.AddRange(reported);
        EndedAt = endedAt;
        Result = Evaluate(manualResult);
    }

    // 按记录方式检查上报内容，防止漏报导致工序被误判为 OK
    private void EnsureMatchesRecordingMode(List<ProcessParameter> reported, InspectionResult? manualResult)
    {
        if (manualResult is not null && RecordingMode != RecordingMode.ManualJudgment)
            throw new DomainException($"工序 {OperationCode} 不是人工判定工序，不能填写人工判定结果");

        switch (RecordingMode)
        {
            case RecordingMode.HistoryOnly:
                if (reported.Count > 0)
                    throw new DomainException($"工序 {OperationCode} 只记履历，不接收参数");
                break;

            case RecordingMode.Measurement:
                if (reported.Count == 0)
                    throw new DomainException($"工序 {OperationCode} 必须上报测量值");
                var unjudged = reported.FirstOrDefault(p => !p.IsJudged);
                if (unjudged is not null)
                    throw new DomainException($"工序 {OperationCode} 的测量值 {unjudged.Name} 缺少上下限，无法判定");
                break;

            case RecordingMode.ParameterRecording:
                if (reported.Count == 0)
                    throw new DomainException($"工序 {OperationCode} 必须上报工艺参数");
                break;

            case RecordingMode.ManualJudgment:
                if (manualResult is null)
                    throw new DomainException($"工序 {OperationCode} 必须由质检员填写 OK / NG");
                break;
        }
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
