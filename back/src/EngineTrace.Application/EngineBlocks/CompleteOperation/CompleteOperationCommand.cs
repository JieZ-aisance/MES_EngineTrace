using EngineTrace.Domain;

namespace EngineTrace.Application.EngineBlocks.CompleteOperation;

// F4 + F5 + F6：完工上报参数，自动判定，NG 自动挂起
// 设备（PLC / CNC 模拟器）加工结束后上报：结束时间 + 参数 / 测量值；OP170 由质检员填 OK / NG
public record CompleteOperationCommand(
    string SerialNumber,                          // 缸体 SN
    string OperationCode,                         // 工序编号，如 "OP60"
    DateTimeOffset? EndedAt,                      // 设备上报的完工时间；不传则用服务器当前时间
    IReadOnlyList<ParameterInput>? Parameters,    // 上报的参数；只记履历的工序不传或传空
    InspectionResult? ManualResult);              // 只有人工判定工序（OP170）才填

// 一个上报参数：数值参数填 Value + Unit（可带上下限），文本参数（如缸孔等级）只填 TextValue
// 两种放在同一个结构里，是因为设备一次上报的参数列表里可能混着两种
public record ParameterInput(
    string Name,
    ParameterType Type,
    decimal? Value = null,
    string? TextValue = null,
    string? Unit = null,
    decimal? LowerLimit = null,
    decimal? UpperLimit = null);

// 返回给设备：工序结果和缸体最新状态。BlockStatus = OnHold 时设备应把缸体下线
public record CompleteOperationResult(
    Guid OperationRecordId,
    InspectionResult Result,
    EngineBlockStatus BlockStatus);
