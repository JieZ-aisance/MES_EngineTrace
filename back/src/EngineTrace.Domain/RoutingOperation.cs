namespace EngineTrace.Domain;

// 工艺路线里的一道工序定义，如 (60, "OP60", "中间试漏", LeakTester, Measurement, [油道泄漏 ≤ 2.0, 水道泄漏 ≤ 2.0])
// 值对象：没有自己的身份；创建后不可修改
public sealed record RoutingOperation
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int OperationCodeMaxLength = 20;
    public const int NameMaxLength = 100;

    // 顺序号：决定工序先后，防跳序靠它
    public int Sequence { get; }

    // 工序编号：和 OperationRecord.OperationCode 对应
    public string OperationCode { get; }

    public string Name { get; }

    // 这道工序要在哪类设备上做：开工时校验（R18），保证履历里记下的设备是对的
    // Phase 1 每道工序只有一类主设备（见 docs/DomainAnalysis.md 的 EquipmentType 表）
    public EquipmentType EquipmentType { get; }

    // 记录方式：决定完工时必须上报什么
    public RecordingMode RecordingMode { get; }

    // 参数规格：这道工序要上报哪些参数、单位、合格范围（主数据，由工艺工程师维护）
    // 只有测量值、工艺参数两种记录方式有规格；其余为空
    private readonly List<ParameterSpec> _parameters = new();
    public IReadOnlyList<ParameterSpec> Parameters => _parameters.AsReadOnly();

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    // 公开构造函数里的 parameters 是集合，EF 没法通过构造函数传入，所以要这个无参版本
    private RoutingOperation() { OperationCode = null!; Name = null!; }

    public RoutingOperation(
        int sequence,
        string operationCode,
        string name,
        EquipmentType equipmentType,
        RecordingMode recordingMode,
        IEnumerable<ParameterSpec>? parameters = null)
    {
        if (sequence <= 0)
            throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "顺序号必须大于 0");

        Sequence = sequence;
        OperationCode = OperationRecord.NormalizeCode(Error.NotEmpty(operationCode, OperationCodeMaxLength, nameof(operationCode)));
        Name = Error.NotEmpty(name, NameMaxLength, nameof(name));
        EquipmentType = Error.Defined(equipmentType, nameof(equipmentType));
        RecordingMode = Error.Defined(recordingMode, nameof(recordingMode));

        var specs = parameters?.ToList() ?? [];
        EnsureMatchesRecordingMode(specs);
        _parameters.AddRange(specs);
    }

    // 找不到返回 null。名称和 ParameterSpec 一样去掉首尾空格再比较
    public ParameterSpec? FindParameter(string name) =>
        _parameters.FirstOrDefault(p => p.Name == name.Trim());

    // 配置时就检查规格和记录方式是否匹配：配错了在写入路线（如种子数据）时就报错，不用等到生产时才发现
    // 属于主数据配置错误，抛 ArgumentException
    private void EnsureMatchesRecordingMode(List<ParameterSpec> specs)
    {
        if (specs.Any(s => s is null))
            throw new ArgumentException($"工序 {OperationCode} 的参数规格不能为 null", "parameters");

        var duplicate = specs.GroupBy(s => s.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"工序 {OperationCode} 的参数名称 {duplicate.Key} 重复", "parameters");

        switch (RecordingMode)
        {
            case RecordingMode.HistoryOnly:
            case RecordingMode.ManualJudgment:
                if (specs.Count > 0)
                    throw new ArgumentException($"工序 {OperationCode} 的记录方式是 {RecordingMode}，不能配置参数规格", "parameters");
                break;

            case RecordingMode.Measurement:
                if (specs.Count == 0)
                    throw new ArgumentException($"工序 {OperationCode} 是测量值工序，至少要配置一个参数规格", "parameters");
                var unjudged = specs.FirstOrDefault(s => !s.IsJudged);
                if (unjudged is not null)
                    throw new ArgumentException($"工序 {OperationCode} 是测量值工序，参数 {unjudged.Name} 必须有上限或下限", "parameters");
                break;

            case RecordingMode.ParameterRecording:
                if (specs.Count == 0)
                    throw new ArgumentException($"工序 {OperationCode} 是工艺参数工序，至少要配置一个参数规格", "parameters");
                var judged = specs.FirstOrDefault(s => s.IsJudged);
                if (judged is not null)
                    throw new ArgumentException($"工序 {OperationCode} 是工艺参数工序，只记录不判定，参数 {judged.Name} 不能有上下限", "parameters");
                break;
        }
    }
}
