using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.ReleaseEngineBlock;

// F8：编排"放行"这个用例：加载缸体和它的工艺路线 → 调领域方法 → 保存
// "全部工序合格才能放行""只有生产中的缸体能放行"这些规则都在 EngineBlock.Release 里
public class ReleaseEngineBlockHandler
{
    private readonly EngineTraceDbContext _db;

    public ReleaseEngineBlockHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(ReleaseEngineBlockCommand command, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SerialNumber);

        // 1. 加载：缸体（带全部工序记录）和它走的工艺路线。放行要对照路线逐道检查是否合格
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var routing = await _db.GetRoutingAsync(block.RoutingId, ct);

        // 2. 业务规则交给领域：有工序未合格完成、状态不是生产中时抛 DomainException（422）
        //    料架号为空由领域层的 Guard 抛 ArgumentException（400）
        block.Release(routing, command.RackNumber);

        // 3. 保存：状态和料架号
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 同一块缸体同时被放行两次，或放行时正好在被修改：后保存的一方失败
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }
    }
}
