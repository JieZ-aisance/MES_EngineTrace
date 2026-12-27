using EngineTrace.Application.Common;
using EngineTrace.Application.Contracts;
using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.EngineBlocks.GetEngineBlockTrace;

// F9：按 SN 查询履历（Query，不修改数据）
// 读缸体聚合，再把它引用的工单、路线、设备、人员按 Id 批量查出来，拼成给人看的 DTO
// 只读：全部 AsNoTracking，不调用 SaveChanges
public class GetEngineBlockTraceHandler
{
    private readonly EngineTraceDbContext _db;

    public GetEngineBlockTraceHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    public async Task<EngineBlockTraceDto> HandleAsync(GetEngineBlockTraceQuery query, CancellationToken ct = default)
    {
        Require.NotEmpty(query.SerialNumber);
        var sn = query.SerialNumber.Trim();

        // 1. 缸体：工序记录和参数通过 AutoInclude 自动带出
        var block = await _db.EngineBlocks.AsNoTracking().SingleOrDefaultAsync(b => b.SerialNumber == sn, ct)
            ?? throw new NotFoundException($"缸体 {sn} 不存在");

        // 2. 引用的对象：都有外键保证存在，查不到说明数据被破坏（500）
        var workOrder = await _db.WorkOrders.AsNoTracking().SingleAsync(w => w.Id == block.WorkOrderId, ct);
        var routing = await _db.Routings.AsNoTracking().SingleAsync(r => r.Id == block.RoutingId, ct);

        // 设备和人员各查一次，不在循环里逐条查（避免 N+1：18 道工序就是 36 次查询）
        var equipmentIds = block.Operations.Select(o => o.EquipmentId).Distinct().ToList();
        var equipment = await _db.Equipment.AsNoTracking()
            .Where(e => equipmentIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, ct);

        var employeeIds = block.Operations.Select(o => o.EmployeeId)
            .Append(block.ScrappedByEmployeeId ?? Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct().ToList();
        var employees = await _db.Employees.AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, ct);

        // 3. 拼 DTO：工序按路线顺序排列，名称取自路线
        var operations = block.Operations
            .Select(o =>
            {
                var routingOp = routing.Find(o.OperationCode);
                return new OperationTraceDto(
                    Sequence: routingOp?.Sequence ?? int.MaxValue,
                    OperationCode: o.OperationCode,
                    OperationName: routingOp?.Name ?? "",
                    RecordingMode: o.RecordingMode.ToContract(),
                    Equipment: ToDto(equipment[o.EquipmentId]),
                    Employee: ToDto(employees[o.EmployeeId]),
                    StartedAt: o.StartedAt,
                    EndedAt: o.EndedAt,
                    Result: o.Result.ToContract(),
                    Parameters: OrderBySpec(o.Parameters, routingOp).Select(ToDto).ToList());
            })
            .OrderBy(o => o.Sequence)
            .ToList();

        return new EngineBlockTraceDto(
            SerialNumber: block.SerialNumber,
            CastingBatchNumber: block.CastingBatchNumber,
            Status: block.Status.ToContract(),
            WorkOrderNumber: workOrder.OrderNumber,
            ProductModel: workOrder.ProductModel,
            RoutingCode: routing.Code,
            RackNumber: block.RackNumber,
            ScrappedBy: block.ScrappedByEmployeeId is { } inspectorId ? ToDto(employees[inspectorId]) : null,
            ScrappedAt: block.ScrappedAt,
            Operations: operations);
    }

    // 数据库读出的行没有顺序保证，按路线里参数规格的顺序排（螺栓 1 扭矩、螺栓 1 角度、螺栓 2 扭矩…）
    // 规格里找不到的（如路线换版后的旧记录）排在最后，按名称排
    private static IEnumerable<ProcessParameter> OrderBySpec(
        IEnumerable<ProcessParameter> parameters, RoutingOperation? routingOp)
    {
        var specNames = routingOp?.Parameters.Select(s => s.Name).ToList() ?? [];

        return parameters
            .OrderBy(p => specNames.IndexOf(p.Name) is var i and >= 0 ? i : int.MaxValue)
            .ThenBy(p => p.Name, StringComparer.Ordinal);
    }

    private static EquipmentDto ToDto(Equipment e) => new(e.Code, e.Name);

    private static EmployeeDto ToDto(Employee e) => new(e.EmployeeNumber, e.GivenName, e.FamilyName);

    private static ParameterTraceDto ToDto(ProcessParameter p) =>
        new(p.Name, p.Type.ToContract(), p.Value, p.TextValue, p.Unit,
            p.LowerLimit, p.UpperLimit, p.Result.ToContract());
}
