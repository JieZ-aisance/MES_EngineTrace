using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.WorkOrders.GetWorkOrders;

// 工单进度 = 工单本身 + 它名下缸体按状态分组的数量
// 缸体数量在数据库里 GROUP BY 统计，不把缸体全部读到内存
public class GetWorkOrdersHandler
{
    private readonly EngineTraceDbContext _db;

    public GetWorkOrdersHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<WorkOrderProgressDto>> HandleAsync(GetWorkOrdersQuery query, CancellationToken ct = default)
    {
        var workOrders = _db.WorkOrders.AsNoTracking();

        if (query.OrderNumber is not null)
        {
            var number = query.OrderNumber.Trim();
            workOrders = workOrders.Where(w => w.OrderNumber == number);
        }

        var orders = await workOrders
            .Join(_db.Routings, w => w.RoutingId, r => r.Id, (w, r) => new { WorkOrder = w, RoutingCode = r.Code })
            .OrderBy(x => x.WorkOrder.OrderNumber)
            .ToListAsync(ct);

        if (query.OrderNumber is not null && orders.Count == 0)
            throw new NotFoundException($"工单 {query.OrderNumber.Trim()} 不存在");

        var ids = orders.Select(o => o.WorkOrder.Id).ToList();
        var counts = await _db.EngineBlocks.AsNoTracking()
            .Where(b => ids.Contains(b.WorkOrderId))
            .GroupBy(b => new { b.WorkOrderId, b.Status })
            .Select(g => new { g.Key.WorkOrderId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        int Count(Guid workOrderId, EngineBlockStatus status) =>
            counts.FirstOrDefault(c => c.WorkOrderId == workOrderId && c.Status == status)?.Count ?? 0;

        return orders.Select(o => new WorkOrderProgressDto(
                OrderNumber: o.WorkOrder.OrderNumber,
                ProductModel: o.WorkOrder.ProductModel,
                RoutingCode: o.RoutingCode,
                PlannedQuantity: o.WorkOrder.PlannedQuantity,
                ReleasedQuantity: o.WorkOrder.ReleasedQuantity,
                RemainingQuantity: o.WorkOrder.RemainingQuantity,
                InProduction: Count(o.WorkOrder.Id, EngineBlockStatus.InProduction),
                OnHold: Count(o.WorkOrder.Id, EngineBlockStatus.OnHold),
                Scrapped: Count(o.WorkOrder.Id, EngineBlockStatus.Scrapped),
                Completed: Count(o.WorkOrder.Id, EngineBlockStatus.ReadyForAssembly)))
            .ToList();
    }
}
