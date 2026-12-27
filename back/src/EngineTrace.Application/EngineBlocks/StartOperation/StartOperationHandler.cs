using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.StartOperation;

// F3：编排"开工"这个用例：加载缸体、路线、设备、人员 → 调领域方法 → 保存
// 防跳序、挂起件不能开工、同一工序不能做两次等规则都在 EngineBlock.StartOperation 里
// 以后的插件（如刀具寿命检查）会在领域规则通过之后、保存之前接入
public class StartOperationHandler
{
    private readonly EngineTraceDbContext _db;
    private readonly TimeProvider _time;

    public StartOperationHandler(EngineTraceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    // 返回新工序记录的 Id
    public async Task<Guid> HandleAsync(StartOperationCommand command, CancellationToken ct = default)
    {
        Require.NotEmpty(command.SerialNumber);
        Require.NotEmpty(command.OperationCode);
        Require.NotEmpty(command.EquipmentCode);
        Require.NotEmpty(command.EmployeeNumber);

        // 1. 加载：缸体（带全部工序记录）和它走的工艺路线
        var block = await _db.GetEngineBlockAsync(command.SerialNumber, ct);
        var routing = await _db.GetRoutingAsync(block.RoutingId, ct);

        // 2. 需要查库的检查：设备和工号必须存在
        //    不检查的话，要等保存时被外键拒绝，返回的就是一个难懂的数据库错误
        var equipment = await _db.GetEquipmentAsync(command.EquipmentCode, ct);
        var employee = await _db.GetEmployeeAsync(command.EmployeeNumber, ct);

        // 以设备上报的时间为准：那才是实际开工的时刻；没有上报时用服务器时间。晚于服务器时间（超过容差）返回 400
        var startedAt = ReportedTime.Resolve(command.StartedAt, _time, nameof(command.StartedAt));

        // 3. 业务规则交给领域：不允许时抛 DomainException（422），设备据此拒绝开工
        //    传 Equipment、Employee 对象而不是 Id：要看设备类型（R18）和开工人的角色（OP170 人工判定）
        var record = block.StartOperation(routing, command.OperationCode, equipment, employee, startedAt);

        // 4. 保存：新工序记录随缸体聚合一起插入
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 同一块缸体同时收到两个开工请求：先保存的成功，后保存的因为缸体行版本（xmin）变了而失败
            // 开工只新增工序记录、不改缸体自己的列，缸体行本来不会被 UPDATE；
            // 是 EngineTraceDbContext.SaveChanges 把缸体一起标记为修改，xmin 才会被检查
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // 同一道工序重复开工还有 (engine_block_id, operation_code) 唯一约束兜底：
            // 两个请求同时到达时，可能是这条约束先拒绝，而不是 xmin。对调用方来说是同一件事，提示也一样
            throw new ConflictException($"缸体 {block.SerialNumber} 正被其他请求修改，请重试");
        }

        return record.Id;
    }
}
