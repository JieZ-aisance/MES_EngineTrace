using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.GetEngineBlocks;

// 缸体列表：一次查询投影出概要字段，最近一道工序用子查询取，不把履历全部读出来
public class GetEngineBlocksHandler
{
    private const int MaxTake = 500;

    private readonly EngineTraceDbContext _db;

    public GetEngineBlocksHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EngineBlockSummaryDto>> HandleAsync(GetEngineBlocksQuery query, CancellationToken ct = default)
    {
        if (query.Take <= 0)
            throw new ArgumentOutOfRangeException(nameof(query.Take), query.Take, "Take 必须大于 0");

        var blocks = _db.EngineBlocks.AsNoTracking();

        if (query.Status is not null)
            blocks = blocks.Where(b => b.Status == query.Status);

        if (query.WorkOrderNumber is not null)
        {
            var number = query.WorkOrderNumber.Trim();
            blocks = blocks.Where(b => _db.WorkOrders.Any(w => w.Id == b.WorkOrderId && w.OrderNumber == number));
        }

        var rows = await blocks
            .Select(b => new
            {
                b.SerialNumber,
                b.CastingBatchNumber,
                b.Status,
                WorkOrderNumber = _db.WorkOrders.Where(w => w.Id == b.WorkOrderId).Select(w => w.OrderNumber).First(),
                CompletedOperations = b.Operations.Count(o => o.EndedAt != null),
                LastOperationCode = b.Operations
                    .OrderByDescending(o => o.StartedAt).Select(o => o.OperationCode).FirstOrDefault(),
                LastOperationResult = b.Operations
                    .OrderByDescending(o => o.StartedAt).Select(o => o.Result).FirstOrDefault(),
                // 最近一次动作：报废时间，否则各工序完工 / 开工时间里最晚的
                LastActivityAt = b.ScrappedAt
                    ?? b.Operations.Max(o => (DateTimeOffset?)(o.EndedAt ?? o.StartedAt)),
            })
            // 最近有动作的排前面；还没开工过的（刚生成 SN）排最后
            .OrderBy(x => x.LastActivityAt == null)
            .ThenByDescending(x => x.LastActivityAt)
            .ThenBy(x => x.SerialNumber)
            .Take(Math.Min(query.Take, MaxTake))
            .ToListAsync(ct);

        return rows.Select(x => new EngineBlockSummaryDto(
                SerialNumber: x.SerialNumber,
                CastingBatchNumber: x.CastingBatchNumber,
                Status: x.Status,
                WorkOrderNumber: x.WorkOrderNumber,
                CompletedOperations: x.CompletedOperations,
                LastOperationCode: x.LastOperationCode,
                LastOperationResult: x.LastOperationResult,
                LastActivityAt: x.LastActivityAt))
            .ToList();
    }
}
