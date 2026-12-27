namespace EngineTrace.Application.WorkOrders.ImportWorkOrder;

// F1：接收工单（模拟 ERP 下达）
// ERP 只知道业务编号，不知道 MES 里的 Guid，所以路线用编号指定
public record ImportWorkOrderCommand(
    string OrderNumber,       // ERP 工单号，如 "WO-20261210-001"，全厂唯一
    string ProductModel,      // 型号，如 "HR10"
    int PlannedQuantity,      // 计划数量，必须大于 0
    string RoutingCode);      // 工艺路线编号，如 "EB-HR10-V1"，必须已在 MES 中存在
