using EngineTrace.Application.Common;
using EngineTrace.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineTrace.Application.Routings.CreateRoutingVersion;

// 发新版本：查原路线 → 查新编号唯一 → 领域生成新路线 → 保存
// 原路线不动：已有工单的缸体继续按原路线生产（R17）；新工单导入时指向新编号即可
// 顺序是否合法（必须包含全部工序、首末工序不能动、顺序要有变化）在 Routing.CreateVersion 里
public class CreateRoutingVersionHandler
{
    private readonly EngineTraceDbContext _db;

    public CreateRoutingVersionHandler(EngineTraceDbContext db)
    {
        _db = db;
    }

    // 返回新路线的编号
    public async Task<string> HandleAsync(CreateRoutingVersionCommand command, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SourceCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.NewCode);
        ArgumentNullException.ThrowIfNull(command.OperationOrder);

        var newCode = command.NewCode.Trim();

        // 1. 加载原路线
        var source = await _db.GetRoutingByCodeAsync(command.SourceCode, ct);

        // 2. 需要查库的检查：路线编号唯一
        if (await _db.Routings.AnyAsync(r => r.Code == newCode, ct))
            throw new ConflictException($"工艺路线 {newCode} 已存在");

        // 3. 领域生成新版本：顺序不合法抛 DomainException（422）
        var name = string.IsNullOrWhiteSpace(command.NewName) ? source.Name : command.NewName.Trim();
        var routing = source.CreateVersion(newCode, name, command.OperationOrder);

        // 4. 保存。两个请求同时用同一个新编号时，唯一约束拒绝后一个（409）
        _db.Routings.Add(routing);
        await _db.SaveChangesAsync(ct);

        return routing.Code;
    }
}
