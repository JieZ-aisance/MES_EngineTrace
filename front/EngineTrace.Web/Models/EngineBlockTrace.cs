namespace EngineTrace.Web.Models;

// 和后端 GET /engine-blocks/{sn}/trace 返回的 JSON 一一对应
// 后端定义在 EngineTrace.Application/EngineBlocks/GetEngineBlockTrace/EngineBlockTraceDto.cs
// 前端不引用后端项目（那样会把 EF Core 等服务器端依赖带进浏览器），所以在这里复制一份；后端字段改了，这里要同步改

public record EngineBlockTrace(
    string SerialNumber,
    string CastingBatchNumber,
    EngineBlockStatus Status,
    string WorkOrderNumber,
    string ProductModel,
    string RoutingCode,
    string? RackNumber,                    // 放行后才有
    Employee? ScrappedBy,                  // 报废后才有
    DateTimeOffset? ScrappedAt,
    IReadOnlyList<OperationTrace> Operations);

// 一道工序的一次执行
public record OperationTrace(
    int Sequence,
    string OperationCode,
    string OperationName,
    RecordingMode RecordingMode,
    Equipment Equipment,
    Employee Employee,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,               // 未完工时为 null
    InspectionResult? Result,              // 未完工时为 null
    IReadOnlyList<ParameterTrace> Parameters)
{
    public bool IsCompleted => EndedAt is not null;
}

public record ParameterTrace(
    string Name,
    ParameterType Type,
    decimal? Value,                        // 数值参数
    string? TextValue,                     // 文本参数（缸孔等级 A / B / C）
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit,
    InspectionResult? Result);             // 只记录不判定的参数为 null

public record Equipment(string Code, string Name);

public record Employee(string EmployeeNumber, string GivenName, string FamilyName)
{
    public string FullName => $"{GivenName} {FamilyName}";
}

// 枚举名称和后端一致：后端 JSON 里枚举按名称传（"OnHold"、"NG"），前端按名称读
public enum EngineBlockStatus { InProduction, OnHold, Scrapped, ReadyForAssembly }

public enum RecordingMode { HistoryOnly, Measurement, ParameterRecording, ManualJudgment }

public enum InspectionResult { OK, NG }

public enum ParameterType
{
    Temperature, Pressure, Duration, BoltTorque, BoltAngle, Dimension, Cleanliness, LeakRate, BoreGrade
}
