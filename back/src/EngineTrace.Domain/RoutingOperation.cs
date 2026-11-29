namespace EngineTrace.Domain;

// 工艺路线里的一道工序定义，如 (60, "OP60", "中间试漏", Measurement)
// 值对象：没有自己的身份，字段都相同就是同一道工序定义；创建后不可修改
public sealed record RoutingOperation
{
    // 顺序号：决定工序先后，防跳序靠它
    public int Sequence { get; }

    // 工序编号：和 OperationRecord.OperationCode 对应
    public string OperationCode { get; }

    public string Name { get; }

    // 记录方式：决定完工时必须上报什么
    public RecordingMode RecordingMode { get; }

    public RoutingOperation(int sequence, string operationCode, string name, RecordingMode recordingMode)
    {
        if (sequence <= 0)
            throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "顺序号必须大于 0");

        Sequence = sequence;
        OperationCode = OperationRecord.NormalizeCode(Guard.NotEmpty(operationCode, nameof(operationCode)));
        Name = Guard.NotEmpty(name, nameof(name));
        RecordingMode = Guard.Defined(recordingMode, nameof(recordingMode));
    }
}
