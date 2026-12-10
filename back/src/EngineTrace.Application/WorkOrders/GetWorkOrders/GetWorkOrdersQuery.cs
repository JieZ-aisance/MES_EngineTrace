namespace EngineTrace.Application.WorkOrders.GetWorkOrders;

// 查询工单进度（Query，不修改数据）
// OrderNumber 为 null 时返回全部工单；否则只返回这一张，查不到 404
public record GetWorkOrdersQuery(string? OrderNumber = null);
