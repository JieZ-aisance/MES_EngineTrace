using EngineTrace.Domain;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.Common;

// 按业务编号查对象，查不到就抛 NotFoundException（Api 层转成 404）
// 现场只知道 SN、工号、设备编号，不知道 Guid，所以各用例都从业务编号开始查
// 编号先去掉首尾空格：领域层保存时也去掉了，两边一致才查得到
public static class LookupExtensions
{
    // 缸体会自动带出全部工序记录和参数（EngineBlockConfiguration 里配置了 AutoInclude），规则才判断得对
    public static async Task<EngineBlock> GetEngineBlockAsync(
        this EngineTraceDbContext db, string serialNumber, CancellationToken ct)
    {
        var sn = serialNumber.Trim();
        return await db.EngineBlocks.SingleOrDefaultAsync(b => b.SerialNumber == sn, ct)
            ?? throw new NotFoundException($"缸体 {sn} 不存在");
    }

    public static async Task<Equipment> GetEquipmentAsync(
        this EngineTraceDbContext db, string equipmentCode, CancellationToken ct)
    {
        var code = equipmentCode.Trim();
        return await db.Equipment.SingleOrDefaultAsync(e => e.Code == code, ct)
            ?? throw new NotFoundException($"设备 {code} 不存在");
    }

    public static async Task<Employee> GetEmployeeAsync(
        this EngineTraceDbContext db, string employeeNumber, CancellationToken ct)
    {
        var number = employeeNumber.Trim();
        return await db.Employees.SingleOrDefaultAsync(e => e.EmployeeNumber == number, ct)
            ?? throw new NotFoundException($"工号 {number} 不存在");
    }

    // 按路线编号查（外部系统如 ERP 只知道编号），查不到是调用方传错了，404
    public static async Task<Routing> GetRoutingByCodeAsync(
        this EngineTraceDbContext db, string routingCode, CancellationToken ct)
    {
        var code = routingCode.Trim();
        return await db.Routings.SingleOrDefaultAsync(r => r.Code == code, ct)
            ?? throw new NotFoundException($"工艺路线 {code} 不存在");
    }

    // 按 Id 取缸体所走的工艺路线。缸体的 RoutingId 有外键保证，查不到说明数据被破坏，属于程序错误（500）
    // 路线工序是从属类型，EF 会随路线一起读出，不需要 Include
    public static Task<Routing> GetRoutingAsync(
        this EngineTraceDbContext db, Guid routingId, CancellationToken ct) =>
        db.Routings.SingleAsync(r => r.Id == routingId, ct);
}
