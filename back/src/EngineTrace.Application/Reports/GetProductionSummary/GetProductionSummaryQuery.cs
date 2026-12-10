namespace EngineTrace.Application.Reports.GetProductionSummary;

// 生产概览（Query，不修改数据）。区间 [From, To)，都不传表示全部历史
public record GetProductionSummaryQuery(DateTimeOffset? From = null, DateTimeOffset? To = null);
