using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using EngineTrace.Plugins.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.StartOperation;

// F3：编排"开工"这个用例：加载缸体、路线、设备、人员 → 调领域方法 → 保存
// 防跳序、挂起件不能开工、同一工序不能做两次等规则都在 EngineBlock.StartOperation 里
// 插件的开工检查（如刀具寿命）在领域规则通过之后、保存之前接入
public class StartOperationHandler
{
    private readonly EngineTraceDbContext _db;
    private readonly TimeProvider _time;
    private readonly IReadOnlyList<IOperationStartGuard> _guards;

    // guards：插件注册的开工检查，没装插件时为空
    public StartOperationHandler(EngineTraceDbContext db, TimeProvider time, IEnumerable<IOperationStartGuard>? guards = null)
    {
        _db = db;
        _time = time;
        _guards = guards?.ToList() ?? [];
    }

    // 返回作业指令：新工序记录的 Id + 程序号 + 要上报的参数规格（MES → 设备）
    public async Task<StartOperationResult> HandleAsync(StartOperationCommand command, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SerialNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.OperationCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.EquipmentCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.EmployeeNumber);

        // 1. 加载：缸体（带全部工序记录）和它走的工艺路线
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var routing = await _db.GetRoutingAsync(block.RoutingId, ct);

        // 2. 需要查库的检查：设备和工号必须存在
        //    不检查的话，要等保存时被外键拒绝，返回的就是一个难懂的数据库错误
        var equipment = await _db.GetEquipmentAsync(command.EquipmentCode, ct);
        var employee = await _db.GetEmployeeAsync(command.EmployeeNumber, ct);

        // 以设备上报的时间为准：那才是实际开工的时刻；没有上报时用服务器时间
        var startedAt = command.StartedAt ?? _time.GetUtcNow();

        // 3. 业务规则交给领域：不允许时抛 DomainException（422），设备据此拒绝开工
        //    传 Employee 对象而不是 Id：人工判定工序（OP170）要看开工人的角色
        var record = block.StartOperation(routing, command.OperationCode, equipment.Id, employee, startedAt);

        // 4. 插件检查：MES 自己的规则都通过了，再问插件（如刀具寿命到了不许开工）
        //    插件拒绝时抛 PluginRejectionException（422），还没保存，这次开工不会留下记录
        var context = new OperationStartContext(
            block.SerialNumber, record.OperationCode, equipment.Code, employee.EmployeeNumber, startedAt);
        foreach (var guard in _guards)
            await guard.CheckAsync(context, ct);

        // 5. 保存：新工序记录随缸体聚合一起插入
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 同一块缸体同时收到两个开工请求：先保存的成功，后保存的因为缸体行版本（xmin）变了而失败
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }

        var operation = routing.Find(record.OperationCode)!;
        return new StartOperationResult(
            record.Id,
            operation.OperationCode,
            operation.Name,
            operation.RecordingMode,
            operation.ProgramNumber,
            operation.Parameters
                .Select(p => new ParameterInstructionDto(p.Name, p.Type, p.Unit, p.LowerLimit, p.UpperLimit))
                .ToList());
    }
}
