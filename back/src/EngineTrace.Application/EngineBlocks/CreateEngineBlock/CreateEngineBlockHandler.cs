using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.CreateEngineBlock;

// F2：编排"生成 SN"这个用例：加载工单 → 查 SN 唯一 → 调领域方法 → 保存
// 业务规则（是否超出计划数量）不在这里判断，由 WorkOrder.CreateEngineBlock 负责
public class CreateEngineBlockHandler
{
    private readonly EngineTraceDbContext _db;

    public CreateEngineBlockHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    // 返回新缸体的 Id
    public async Task<Guid> HandleAsync(CreateEngineBlockCommand command, CancellationToken ct = default)
    {
        // 下面要用这两个值查库，先确认不为空；领域层会再做完整校验
        Require.NotEmpty(command.WorkOrderNumber);
        Require.NotEmpty(command.SerialNumber);

        // 领域层会去掉首尾空格再保存，查重时也要用去掉空格后的值，否则 " SN-001" 会漏过检查
        var orderNumber = command.WorkOrderNumber.Trim();
        var serialNumber = command.SerialNumber.Trim();

        // 1. 加载聚合
        var workOrder = await _db.WorkOrders.SingleOrDefaultAsync(w => w.OrderNumber == orderNumber, ct)
            ?? throw new NotFoundException($"工单 {orderNumber} 不存在");

        // 2. 需要查库才能做的检查：SN 全厂唯一（领域层不知道数据库，做不了这个判断）
        if (await _db.EngineBlocks.AnyAsync(b => b.SerialNumber == serialNumber, ct))
            throw new ConflictException($"SN {serialNumber} 已存在");

        // 3. 业务规则交给领域：超出计划数量时抛 DomainException
        var block = workOrder.CreateEngineBlock(serialNumber, command.CastingBatchNumber);

        // 4. 保存：新增缸体 + 工单已生成数量 +1，在同一个事务里提交
        _db.EngineBlocks.Add(block);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 两个工位同时从这张工单生成 SN：先保存的成功，后保存的因为工单行版本（xmin）变了而失败
            // 不自动重试，让调用方重新提交，重新提交时会按最新的数量再判断一次
            throw new ConflictException($"工单 {orderNumber} 正被其他请求修改，请重试");
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // 两个请求同时用同一个 SN：都通过了上面的查重，数据库的唯一约束拒绝后保存的那个
            throw new ConflictException($"SN {serialNumber} 已存在");
        }

        return block.Id;
    }
}
