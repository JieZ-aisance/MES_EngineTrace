using EngineTrace.Application.Contracts;

namespace EngineTrace.Application.EngineBlocks.GetEngineBlockTrace;

// F9：履历 → 工序 → 参数，三层 DTO
// 只给读的人看：跨聚合的 Id 都换成了业务编号和名称（设备编号、工号、工单号），不暴露 Guid
public record EngineBlockTraceDto(
    string SerialNumber,
    string CastingBatchNumber,
    EngineBlockStatus Status,
    string WorkOrderNumber,
    string ProductModel,
    string RoutingCode,
    string? RackNumber,                    // 放行后才有
    EmployeeDto? ScrappedBy,               // 报废后才有
    DateTimeOffset? ScrappedAt,
    IReadOnlyList<OperationTraceDto> Operations);

// 一道工序的一次执行：在哪台设备、谁做的、什么时候、结果如何
public record OperationTraceDto(
    int Sequence,
    string OperationCode,
    string OperationName,
    RecordingMode RecordingMode,
    EquipmentDto Equipment,
    EmployeeDto Employee,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,               // 未完工时为 null
    InspectionResult? Result,              // 未完工时为 null
    IReadOnlyList<ParameterTraceDto> Parameters);

public record ParameterTraceDto(
    string Name,
    ParameterType Type,
    decimal? Value,
    string? TextValue,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit,
    InspectionResult? Result);             // 只记录不判定的参数为 null

public record EquipmentDto(string Code, string Name);

public record EmployeeDto(string EmployeeNumber, string GivenName, string FamilyName);
