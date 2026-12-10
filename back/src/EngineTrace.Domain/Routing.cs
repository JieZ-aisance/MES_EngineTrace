namespace EngineTrace.Domain;

// 工艺路线：一种缸体型号要依次经过哪些工序
// "工艺路线是数据，不是代码"：OP10–OP180 通过种子数据配置，代码里不写死任何 OP
public class Routing : Entity
{
    // 路线编号，如 "EB-HR10-V1"
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    // 从数据库读回来时行的顺序没有保证，所以对外总是按顺序号排序后返回，
    // 防跳序也按顺序号判断，不依赖列表里的位置
    private readonly List<RoutingOperation> _operations = new();
    public IReadOnlyList<RoutingOperation> Operations =>
        _operations.OrderBy(o => o.Sequence).ToList().AsReadOnly();

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private Routing() { }

    public Routing(string code, string name, IEnumerable<RoutingOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        var sorted = operations.OrderBy(o => o.Sequence).ToList();

        if (sorted.Count == 0)
            throw new ArgumentException("工艺路线至少要有一道工序", nameof(operations));
        if (sorted.Select(o => o.Sequence).Distinct().Count() != sorted.Count)
            throw new ArgumentException("顺序号不能重复", nameof(operations));
        if (sorted.Select(o => o.OperationCode).Distinct().Count() != sorted.Count)
            throw new ArgumentException("工序编号不能重复", nameof(operations));

        Code = Guard.NotEmpty(code, nameof(code));
        Name = Guard.NotEmpty(name, nameof(name));
        _operations.AddRange(sorted);
    }

    // 按新的工序顺序发一个新版本（规则 R17：已发布的路线不原地修改）
    // operationOrder：全部工序编号的新顺序。工序本身（名称、记录方式、参数规格、程序号）原样带到新版本，
    // 顺序号重新编为 10、20、30…
    // 第一道（生成 SN、打码）和最后一道（放行前的最后检查）不能移动
    public Routing CreateVersion(string newCode, string newName, IReadOnlyList<string> operationOrder)
    {
        ArgumentNullException.ThrowIfNull(operationOrder);

        var order = operationOrder.Select(OperationRecord.NormalizeCode).ToList();
        var current = Operations;
        var currentCodes = current.Select(o => o.OperationCode).ToList();

        var duplicated = order.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicated.Count > 0)
            throw new DomainException($"新顺序里工序重复：{string.Join("、", duplicated)}");

        var unknown = order.Except(currentCodes).ToList();
        if (unknown.Count > 0)
            throw new DomainException($"工艺路线 {Code} 里没有工序：{string.Join("、", unknown)}");

        var missing = currentCodes.Except(order).ToList();
        if (missing.Count > 0)
            throw new DomainException($"新顺序缺少工序：{string.Join("、", missing)}（新版本必须包含全部工序）");

        if (order.SequenceEqual(currentCodes))
            throw new DomainException("工序顺序没有变化，不需要发新版本");

        if (order[0] != currentCodes[0])
            throw new DomainException($"第一道工序 {currentCodes[0]} 不能移动：缸体在这里生成 SN、打码");
        if (order[^1] != currentCodes[^1])
            throw new DomainException($"最后一道工序 {currentCodes[^1]} 不能移动：放行前的最后一道检查");

        var operations = order.Select((code, i) =>
        {
            var source = current.Single(o => o.OperationCode == code);
            return new RoutingOperation(
                (i + 1) * 10, source.OperationCode, source.Name, source.RecordingMode,
                source.Parameters, source.ProgramNumber);
        });

        return new Routing(newCode, newName, operations);
    }

    // 找不到返回 null
    public RoutingOperation? Find(string operationCode)
    {
        var code = OperationRecord.NormalizeCode(operationCode);
        return _operations.FirstOrDefault(o => o.OperationCode == code);
    }

    // 上一道工序；第一道工序返回 null
    public RoutingOperation? GetPrevious(string operationCode)
    {
        var current = Find(operationCode)
            ?? throw new ArgumentException(
                $"工艺路线 {Code} 中没有工序 {OperationRecord.NormalizeCode(operationCode)}", nameof(operationCode));

        return _operations
            .Where(o => o.Sequence < current.Sequence)
            .MaxBy(o => o.Sequence);
    }
}
