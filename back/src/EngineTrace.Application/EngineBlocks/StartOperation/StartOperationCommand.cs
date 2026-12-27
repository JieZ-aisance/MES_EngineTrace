namespace EngineTrace.Application.EngineBlocks.StartOperation;

// F3：开工（设备扫码后请求互锁）
// 设备读到 SN 后问 MES"这件能不能在这道工序开工"：允许就记录开工，不允许就返回原因（422）
public record StartOperationCommand(
    string SerialNumber,         // 缸体 SN
    string OperationCode,        // 工序编号，如 "OP60"
    string EquipmentCode,        // 设备编号，如 "LT-01"
    string EmployeeNumber,       // 操作工工号
    DateTimeOffset? StartedAt);  // 设备上报的开工时间；不传则用服务器当前时间
