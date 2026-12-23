using EngineTrace.Application.Contracts;

namespace EngineTrace.Application.EngineBlocks.CompleteOperation;

// F4 + F5 + F6：完工上报参数，自动判定，NG 自动挂起
// 设备（PLC / CNC 模拟器）加工结束后上报：结束时间 + 参数 / 测量值；OP170 由质检员填 OK / NG
// 判定标准（上下限）不在这里：由 MES 的工艺路线维护，设备改不了
public record CompleteOperationCommand(
    string SerialNumber,                          // 缸体 SN
    string OperationCode,                         // 工序编号，如 "OP60"
    DateTimeOffset? EndedAt,                      // 设备上报的完工时间；不传则用服务器当前时间
    IReadOnlyList<ParameterInput>? Parameters,    // 上报的参数；只记履历的工序不传或传空
    InspectionResult? ManualResult);              // 只有人工判定工序（OP170）才填

// 一个上报值：只有名称和值。类型、单位、上下限由 MES 按名称从工艺路线的参数规格里取，设备不传
// 数值和文本二选一：缸孔等级填 TextValue，其余填 Value
public record ParameterInput(
    string Name,
    decimal? Value = null,
    string? TextValue = null);

// 返回给设备：工序结果和缸体最新状态。BlockStatus = OnHold 时设备应把缸体下线
public record CompleteOperationResult(
    Guid OperationRecordId,
    InspectionResult Result,
    EngineBlockStatus BlockStatus);
