namespace EngineTrace.Application.WorkOrders.GetWorkOrders;

// 工单进度：MES 回报 ERP 的内容（完工数量、报废数量），也给前端工单页和 AI 生产报告用
// 各状态数量按缸体当前状态统计：Released = InProduction + OnHold + Scrapped + Completed
public record WorkOrderProgressDto(
    string OrderNumber,
    string ProductModel,
    string RoutingCode,
    int PlannedQuantity,
    int ReleasedQuantity,      // 已生成 SN 的数量（报废件也计入，不退回名额）
    int RemainingQuantity,     // 还能生成多少个 SN
    int InProduction,          // 生产中
    int OnHold,                // 挂起，等质检员处置
    int Scrapped,              // 报废
    int Completed);            // 已放行、可交付装配（完工数量）
