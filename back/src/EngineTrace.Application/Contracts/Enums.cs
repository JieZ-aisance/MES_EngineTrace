namespace EngineTrace.Application.Contracts;

// Application 对外（Api）使用的枚举：和 Domain 里的同名枚举一一对应，值的名称完全相同
// 为什么要另写一份：分层规则是 Api 只引用 Application，不引用 Domain。
// 命令和 DTO 里如果直接用领域枚举，Api 一用到这些类型就会引用 Domain（LayerDependencyTests 会失败）
// JSON 里按名称读写（"OK"、"OnHold"），所以对调用方来说和直接用领域枚举没有区别
// 领域枚举加了新值，这里要同步加：名称对不上时，LayerDependencyTests 里的检查会失败

public enum InspectionResult
{
    OK,
    NG,
}

public enum EngineBlockStatus
{
    InProduction,
    OnHold,
    Scrapped,
    ReadyForAssembly,
}

public enum RecordingMode
{
    HistoryOnly,
    Measurement,
    ParameterRecording,
    ManualJudgment,
}

public enum ParameterType
{
    Temperature,
    Pressure,
    Duration,
    BoltTorque,
    BoltAngle,
    Dimension,
    Cleanliness,
    LeakRate,
    BoreGrade,
}
