using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.Routings.GetRoutings;

// 工艺路线查询：列表（前端选路线、导入工单时选路线）和单条详情（工序、参数规格，按顺序）
public class GetRoutingsHandler
{
    private readonly EngineTraceDbContext _db;

    public GetRoutingsHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RoutingSummaryDto>> ListAsync(CancellationToken ct = default)
    {
        var routings = await _db.Routings.AsNoTracking().OrderBy(r => r.Code).ToListAsync(ct);
        var usage = await CountWorkOrdersAsync(ct);

        return routings
            .Select(r => new RoutingSummaryDto(r.Code, r.Name, r.Operations.Count, usage.GetValueOrDefault(r.Id)))
            .ToList();
    }

    public async Task<RoutingDetailDto> GetAsync(string code, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var routing = await _db.GetRoutingByCodeAsync(code, ct);
        var workOrders = await _db.WorkOrders.CountAsync(w => w.RoutingId == routing.Id, ct);

        return new RoutingDetailDto(routing.Code, routing.Name, workOrders,
            routing.Operations.Select(ToDto).ToList());
    }

    private Task<Dictionary<Guid, int>> CountWorkOrdersAsync(CancellationToken ct) =>
        _db.WorkOrders
            .GroupBy(w => w.RoutingId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    private static RoutingOperationDto ToDto(RoutingOperation o) => new(
        o.Sequence, o.OperationCode, o.Name, o.RecordingMode, o.ProgramNumber,
        o.Parameters.Select(p => new ParameterSpecDto(p.Name, p.Type, p.Unit, p.LowerLimit, p.UpperLimit)).ToList());
}
