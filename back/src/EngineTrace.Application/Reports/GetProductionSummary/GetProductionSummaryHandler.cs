using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.Reports.GetProductionSummary;

// 生产概览：全部统计都在数据库里 GROUP BY / COUNT，不把履历读到内存
//
// 时间口径（Phase 1 没有单独的"放行时间""投入时间"字段，用工序记录的时间代替）：
// - 投入：缸体第一道工序的开工时间
// - 完工下线：已放行的缸体，最后一道工序的完工时间（放行紧跟在 OP180 完工之后）
// - 报废：ScrappedAt
// - 工序统计：工序记录的完工时间
public class GetProductionSummaryHandler
{
    private const int TopNgParameterCount = 10;

    private readonly EngineTraceDbContext _db;

    public GetProductionSummaryHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task<ProductionSummaryDto> HandleAsync(GetProductionSummaryQuery query, CancellationToken ct = default)
    {
        // PostgreSQL 的 timestamptz 参数必须是 UTC
        var from = query.From?.ToUniversalTime();
        var to = query.To?.ToUniversalTime();

        if (from is not null && to is not null && from >= to)
            throw new ArgumentException($"开始时间 {from} 必须早于结束时间 {to}");

        var blocks = _db.EngineBlocks.AsNoTracking();

        // 1. 当前状态快照
        var statusCounts = await blocks
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        int StatusCount(EngineBlockStatus s) => statusCounts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var current = new CurrentStatusDto(
            Total: statusCounts.Sum(c => c.Count),
            InProduction: StatusCount(EngineBlockStatus.InProduction),
            OnHold: StatusCount(EngineBlockStatus.OnHold),
            Scrapped: StatusCount(EngineBlockStatus.Scrapped),
            ReadyForAssembly: StatusCount(EngineBlockStatus.ReadyForAssembly));

        // 2. 区间产出
        var started = await blocks
            .Where(b => b.Operations.Any())
            .Select(b => b.Operations.Min(o => o.StartedAt))
            .Where(t => (from == null || t >= from) && (to == null || t < to))
            .CountAsync(ct);

        var completed = await blocks
            .Where(b => b.Status == EngineBlockStatus.ReadyForAssembly)
            .Select(b => b.Operations.Max(o => o.EndedAt))
            .Where(t => t != null && (from == null || t >= from) && (to == null || t < to))
            .CountAsync(ct);

        var scrapped = await blocks
            .CountAsync(b => b.ScrappedAt != null
                             && (from == null || b.ScrappedAt >= from)
                             && (to == null || b.ScrappedAt < to), ct);

        decimal? yieldRate = completed + scrapped == 0
            ? null
            : Math.Round((decimal)completed / (completed + scrapped), 4);

        // 3. 各工序完工数和 NG 数（按完工时间落在区间内的工序记录统计）
        var operations = blocks.SelectMany(b => b.Operations)
            .Where(o => o.EndedAt != null
                        && (from == null || o.EndedAt >= from)
                        && (to == null || o.EndedAt < to));

        var opStats = await operations
            .GroupBy(o => o.OperationCode)
            .Select(g => new
            {
                OperationCode = g.Key,
                Completed = g.Count(),
                Ng = g.Count(o => o.Result == InspectionResult.NG),
            })
            .ToListAsync(ct);

        // 按路线顺序排：工序编号 → 顺序号（多条路线时取最小的顺序号）
        var sequences = (await _db.Routings.AsNoTracking().ToListAsync(ct))
            .SelectMany(r => r.Operations)
            .GroupBy(o => o.OperationCode)
            .ToDictionary(g => g.Key, g => g.Min(o => o.Sequence));

        var operationStats = opStats
            .OrderBy(s => sequences.GetValueOrDefault(s.OperationCode, int.MaxValue))
            .ThenBy(s => s.OperationCode, StringComparer.Ordinal)
            .Select(s => new OperationStatDto(
                s.OperationCode,
                s.Completed,
                s.Ng,
                s.Completed == 0 ? null : Math.Round((decimal)s.Ng / s.Completed, 4)))
            .ToList();

        // 4. NG 次数最多的参数：看是哪个检验项最常超差（如哪颗螺栓、哪个泄漏值）
        var topNg = await operations
            .SelectMany(o => o.Parameters
                .Where(p => p.Result == InspectionResult.NG)
                .Select(p => new { o.OperationCode, p.Name, p.Type }))
            .GroupBy(x => new { x.OperationCode, x.Name, x.Type })
            .Select(g => new { g.Key.OperationCode, g.Key.Name, g.Key.Type, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.OperationCode)
            .ThenBy(x => x.Name)
            .Take(TopNgParameterCount)
            .ToListAsync(ct);

        return new ProductionSummaryDto(
            From: from,
            To: to,
            Current: current,
            Period: new PeriodOutputDto(started, completed, scrapped, yieldRate),
            Operations: operationStats,
            TopNgParameters: topNg.Select(x => new NgParameterDto(x.OperationCode, x.Name, x.Type, x.Count)).ToList());
    }
}
