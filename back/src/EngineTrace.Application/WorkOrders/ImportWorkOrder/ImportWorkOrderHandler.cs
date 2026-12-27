using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.WorkOrders.ImportWorkOrder;

// F1：编排"接收工单"这个用例：查路线 → 查工单号唯一 → 创建工单 → 保存
// 计划数量必须大于 0 等规则在 WorkOrder 的构造函数里
public class ImportWorkOrderHandler
{
    private readonly EngineTraceDbContext _db;

    public ImportWorkOrderHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    // 返回新工单的 Id
    public async Task<Guid> HandleAsync(ImportWorkOrderCommand command, CancellationToken ct = default)
    {
        Require.NotEmpty(command.OrderNumber);
        Require.NotEmpty(command.RoutingCode);

        var orderNumber = command.OrderNumber.Trim();

        // 1. 路线必须已存在：路线是 MES 的工艺主数据，由工艺工程师维护，不随工单导入
        var routing = await _db.GetRoutingByCodeAsync(command.RoutingCode, ct);

        // 2. 需要查库的检查：工单号全厂唯一。ERP 重复下发同一张工单时返回 409，不会生成两张
        if (await _db.WorkOrders.AnyAsync(w => w.OrderNumber == orderNumber, ct))
            throw new ConflictException($"工单 {orderNumber} 已存在");

        // 3. 创建：计划数量不合法、型号为空时抛 ValidationException（400）
        var workOrder = new WorkOrder(orderNumber, command.ProductModel, command.PlannedQuantity, routing.Id);

        // 4. 保存
        _db.WorkOrders.Add(workOrder);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // 两个请求同时导入同一工单号：都通过了上面的查重，数据库的唯一约束拒绝后保存的那个
            throw new ConflictException($"工单 {orderNumber} 已存在");
        }

        return workOrder.Id;
    }
}
