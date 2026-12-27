using EngineTrace.Application.Common;
using EngineTrace.Application.Contracts;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.CompleteOperation;

// F4 + F5 + F6：编排"完工"这个用例：加载缸体和路线 → 调领域方法 → 保存
// 上报值和参数规格的匹配（漏报、多报、类型不符）、上下限判定、NG 自动挂起，这些规则都在 EngineBlock.CompleteOperation 里
public class CompleteOperationHandler
{
    private readonly EngineTraceDbContext _db;
    private readonly TimeProvider _time;

    public CompleteOperationHandler(EngineTraceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<CompleteOperationResult> HandleAsync(CompleteOperationCommand command, CancellationToken ct = default)
    {
        Require.NotEmpty(command.SerialNumber);
        Require.NotEmpty(command.OperationCode);

        // 1. 加载：缸体（带全部工序记录和参数）和它走的工艺路线（带参数规格，判定标准以它为准）
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var routing = await _db.GetRoutingAsync(block.RoutingId, ct);

        // 2. 上报内容 → 领域输入。名称为空、数值和文本都填或都不填时抛 ValidationException（400）
        var values = (command.Parameters ?? [])
            .Select(p => new ReportedValue(p.Name, p.Value, p.TextValue))
            .ToList();

        // 以设备上报的时间为准；没有上报时用服务器时间。晚于服务器时间（超过容差）返回 400
        var endedAt = ReportedTime.Resolve(command.EndedAt, _time, nameof(command.EndedAt));

        // 3. 业务规则交给领域：没在做这道工序、漏报、多报、类型不符等抛 DomainException（422）；NG 时缸体自动挂起
        //    人工判定结果从 Application 的枚举转成领域枚举
        var manualResult = command.ManualResult.ToDomain();
        var record = block.CompleteOperation(routing, command.OperationCode, endedAt, values, manualResult);

        // 4. 保存：工序记录的完工信息、新参数、缸体状态，在同一个事务里提交
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 同一块缸体同时收到两个请求（如设备重发完工）：后保存的因为缸体行版本（xmin）变了而失败，事务整体回滚
            // 完工合格时缸体自己的列没变，是 EngineTraceDbContext.SaveChanges 把缸体一起标记为修改，xmin 才会被检查
            // 不是同时到达、而是先后到达的重复完工，第二次会在领域层被拒绝（工序已完工 → 422）
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }

        return new CompleteOperationResult(
            record.Id,
            record.Result!.Value.ToContract(),
            block.Status.ToContract());
    }
}
