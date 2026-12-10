using EngineTrace.Application.Common;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using EngineTrace.Plugins.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EngineTrace.Application.EngineBlocks.CompleteOperation;

// F4 + F5 + F6：编排"完工"这个用例：加载缸体和路线 → 调领域方法 → 保存
// 上报值和参数规格的匹配（漏报、多报、类型不符）、上下限判定、NG 自动挂起，这些规则都在 EngineBlock.CompleteOperation 里
// 完工保存成功之后，通知插件（如刀具管理给刀具计数）
public class CompleteOperationHandler
{
    private readonly EngineTraceDbContext _db;
    private readonly TimeProvider _time;
    private readonly IReadOnlyList<IOperationCompletedObserver> _observers;
    private readonly ILogger _logger;

    // observers：插件注册的完工通知，没装插件时为空
    public CompleteOperationHandler(
        EngineTraceDbContext db,
        TimeProvider time,
        IEnumerable<IOperationCompletedObserver>? observers = null,
        ILogger<CompleteOperationHandler>? logger = null)
    {
        _db = db;
        _time = time;
        _observers = observers?.ToList() ?? [];
        _logger = logger ?? NullLogger<CompleteOperationHandler>.Instance;
    }

    public async Task<CompleteOperationResult> HandleAsync(CompleteOperationCommand command, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SerialNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.OperationCode);

        // 1. 加载：缸体（带全部工序记录和参数）和它走的工艺路线（带参数规格，判定标准以它为准）
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var routing = await _db.GetRoutingAsync(block.RoutingId, ct);

        // 2. 上报内容 → 领域输入。名称为空、数值和文本都填或都不填时抛 ArgumentException（400）
        var values = (command.Parameters ?? [])
            .Select(p => new ReportedValue(p.Name, p.Value, p.TextValue))
            .ToList();

        // 以设备上报的时间为准；没有上报时用服务器时间
        var endedAt = command.EndedAt ?? _time.GetUtcNow();

        // 3. 业务规则交给领域：没在做这道工序、漏报、多报、类型不符等抛 DomainException（422）；NG 时缸体自动挂起
        var record = block.CompleteOperation(routing, command.OperationCode, endedAt, values, command.ManualResult);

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

        // 5. 通知插件：完工已经生效，插件出错只记日志，不影响返回给设备的结果
        await NotifyObserversAsync(block.SerialNumber, record, ct);

        return new CompleteOperationResult(record.Id, record.Result!.Value, block.Status);
    }

    private async Task NotifyObserversAsync(string serialNumber, OperationRecord record, CancellationToken ct)
    {
        if (_observers.Count == 0)
            return;

        // 插件只认业务编号：把记录里的设备 Id、人员 Id 换成设备编号、工号
        var equipmentCode = await _db.Equipment
            .Where(e => e.Id == record.EquipmentId).Select(e => e.Code).SingleAsync(ct);
        var employeeNumber = await _db.Employees
            .Where(e => e.Id == record.EmployeeId).Select(e => e.EmployeeNumber).SingleAsync(ct);

        var context = new OperationCompletedContext(
            serialNumber, record.OperationCode, equipmentCode, employeeNumber,
            record.EndedAt!.Value, record.Result == InspectionResult.OK);

        foreach (var observer in _observers)
        {
            try
            {
                await observer.OnCompletedAsync(context, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "插件 {Observer} 处理完工通知失败：{SerialNumber} {OperationCode}",
                    observer.GetType().FullName, serialNumber, record.OperationCode);
            }
        }
    }
}
