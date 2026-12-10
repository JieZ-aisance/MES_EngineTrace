using EngineTrace.Domain;

namespace EngineTrace.Application.Reports.GetProductionSummary;

// 生产概览：产量、合格率、各工序故障（NG）率，给前端首页和 AI 生产报告（MCP）用
public record ProductionSummaryDto(
    DateTimeOffset? From,                  // 统计区间 [From, To)；为 null 表示不限
    DateTimeOffset? To,
    CurrentStatusDto Current,              // 当前在制状态（快照，不受统计区间影响）
    PeriodOutputDto Period,                // 统计区间内的产出
    IReadOnlyList<OperationStatDto> Operations,     // 各工序完工数和 NG 率，按路线顺序
    IReadOnlyList<NgParameterDto> TopNgParameters); // NG 次数最多的参数（最多 10 个）

// 当前全部缸体按状态的数量
public record CurrentStatusDto(int Total, int InProduction, int OnHold, int Scrapped, int ReadyForAssembly);

public record PeriodOutputDto(
    int Started,          // 投入：第一道工序在区间内开工的缸体数
    int Completed,        // 完工下线：已放行、且最后一道工序在区间内完工的缸体数
    int Scrapped,         // 报废：区间内判定报废的缸体数
    decimal? YieldRate);  // 合格率 = 完工 / (完工 + 报废)；两者都为 0 时为 null

public record OperationStatDto(
    string OperationCode,
    int Completed,        // 区间内完工的次数
    int Ng,               // 其中判定 NG 的次数
    decimal? NgRate);     // NG / 完工；没有完工时为 null

public record NgParameterDto(string OperationCode, string ParameterName, ParameterType Type, int NgCount);
