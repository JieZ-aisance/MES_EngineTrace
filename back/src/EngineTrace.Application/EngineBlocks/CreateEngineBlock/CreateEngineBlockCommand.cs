namespace EngineTrace.Application.EngineBlocks.CreateEngineBlock;

// F2：OP10 生成 SN，绑定毛坯批次
// 只装数据，不带行为；record 创建后不可修改，表示"一次请求"
public record CreateEngineBlockCommand(
    string WorkOrderNumber,      // 工单号，如 "WO-20261129-001"
    string SerialNumber,         // OP10 激光打码的 SN
    string CastingBatchNumber);  // 毛坯浇铸批次号