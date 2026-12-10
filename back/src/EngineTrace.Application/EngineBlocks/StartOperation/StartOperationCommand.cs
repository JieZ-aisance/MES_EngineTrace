namespace EngineTrace.Application.EngineBlocks.StartOperation;

// F3：开工（设备扫码后请求互锁）
// 设备读到 SN 后问 MES"这件能不能在这道工序开工"：允许就记录开工，不允许就返回原因（422）
public record StartOperationCommand(
    string SerialNumber,         // 缸体 SN
    string OperationCode,        // 工序编号，如 "OP60"
    string EquipmentCode,        // 设备编号，如 "LT-01"
    string EmployeeNumber,       // 操作工工号
    DateTimeOffset? StartedAt);  // 设备上报的开工时间；不传则用服务器当前时间

// 允许开工时返回给设备的作业指令（MES → PLC / CNC）：用几号程序、完工时要上报哪些参数、合格范围
// 设备据此加工和测量；完工时按 Parameters 里的名称逐项上报（只报名称和值）
public record StartOperationResult(
    Guid OperationRecordId,
    string OperationCode,
    string OperationName,
    Domain.RecordingMode RecordingMode,
    string? ProgramNumber,                              // 没有程序的工序（如人工检验）为 null
    IReadOnlyList<ParameterInstructionDto> Parameters); // 只记履历、人工判定的工序为空

public record ParameterInstructionDto(
    string Name,
    Domain.ParameterType Type,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit);
