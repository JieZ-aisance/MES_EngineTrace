using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.ScrapEngineBlock;

// F7：编排"报废"这个用例：加载缸体和人员 → 调领域方法 → 保存
// "只有挂起件能报废""只有质检员能判"这些规则都在 EngineBlock.Scrap 里
public class ScrapEngineBlockHandler
{
    private readonly EngineTraceDbContext _db;
    private readonly TimeProvider _time;

    public ScrapEngineBlockHandler(EngineTraceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task HandleAsync(ScrapEngineBlockCommand command, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SerialNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.EmployeeNumber);

        // 1. 加载：缸体和判定人。工号不存在返回 404
        //    领域方法要的是 Employee 对象而不是 Id：要看他的角色才能判断有没有权限报废
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var inspector = await _db.GetEmployeeAsync(command.EmployeeNumber, ct);

        // 判定时间用服务器时间：不像开工、完工那样有设备时间可依据，客户端传的时间没法核实
        var scrappedAt = _time.GetUtcNow();

        // 2. 业务规则交给领域：缸体不是挂起状态、判定人不是质检员时抛 DomainException（422）
        block.Scrap(inspector, scrappedAt);

        // 3. 保存：状态、判定人、判定时间
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }
    }
}
