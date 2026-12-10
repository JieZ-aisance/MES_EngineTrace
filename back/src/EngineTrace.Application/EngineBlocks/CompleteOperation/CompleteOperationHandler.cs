using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.CompleteOperation;

// F4 + F5 + F6：编排"完工"这个用例：加载缸体 → 把上报内容转成领域对象 → 调领域方法 → 保存
// 按记录方式检查上报内容、上下限判定、NG 自动挂起，这些规则都在 EngineBlock.CompleteOperation 里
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
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SerialNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.OperationCode);

        // 1. 加载缸体（带全部工序记录和参数）。完工不需要路线：开工时已经把记录方式复制到了工序记录上
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);

        // 2. 上报内容 → 领域对象。格式不对（数值参数没单位、数值和文本都填等）抛 ArgumentException（400）
        var parameters = (command.Parameters ?? []).Select(ToProcessParameter).ToList();

        // 以设备上报的时间为准；没有上报时用服务器时间
        var endedAt = command.EndedAt ?? _time.GetUtcNow();

        // 3. 业务规则交给领域：没在做这道工序、漏报测量值等抛 DomainException（422）；NG 时缸体自动挂起
        block.CompleteOperation(command.OperationCode, endedAt, parameters, command.ManualResult);

        // 4. 保存：工序记录的完工信息、新参数、缸体状态，在同一个事务里提交
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 同一块缸体同时收到两个请求（如重复上报完工）：后保存的因为缸体行版本（xmin）变了而失败
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }

        // 领域层已经统一过大小写，这里按同样的方式找刚完工的记录
        var code = command.OperationCode.Trim().ToUpperInvariant();
        var record = block.Operations.Single(o => o.OperationCode == code);

        return new CompleteOperationResult(record.Id, record.Result!.Value, block.Status);
    }

    // 有 TextValue 就是文本参数，否则是数值参数；参数类型和值是否匹配由 ProcessParameter 的构造函数检查
    private static ProcessParameter ToProcessParameter(ParameterInput p)
    {
        ArgumentNullException.ThrowIfNull(p);

        if (p.TextValue is not null)
        {
            if (p.Value is not null || p.Unit is not null || p.LowerLimit is not null || p.UpperLimit is not null)
                throw new ArgumentException($"参数 {p.Name} 是文本值，不能同时填写数值、单位或上下限");

            return new ProcessParameter(p.Name, p.Type, p.TextValue);
        }

        if (p.Value is null)
            throw new ArgumentException($"参数 {p.Name} 缺少数值");

        // Unit 为 null 时由构造函数里的 Guard 抛 ArgumentException
        return new ProcessParameter(p.Name, p.Type, p.Value.Value, p.Unit!, p.LowerLimit, p.UpperLimit);
    }
}
