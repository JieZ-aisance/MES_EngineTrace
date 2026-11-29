namespace EngineTrace.Domain;

// 工艺路线：一种缸体型号要依次经过哪些工序
// "工艺路线是数据，不是代码"：OP10–OP180 通过种子数据配置，代码里不写死任何 OP
public class Routing : Entity
{
    // 路线编号，如 "EB-HR10-V1"
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    // 按顺序号从小到大排好
    private readonly List<RoutingOperation> _operations = new();
    public IReadOnlyList<RoutingOperation> Operations => _operations.AsReadOnly();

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

    // 找不到返回 null
    public RoutingOperation? Find(string operationCode)
    {
        var code = OperationRecord.NormalizeCode(operationCode);
        return _operations.FirstOrDefault(o => o.OperationCode == code);
    }

    // 上一道工序；第一道工序返回 null
    public RoutingOperation? GetPrevious(string operationCode)
    {
        var code = OperationRecord.NormalizeCode(operationCode);
        var index = _operations.FindIndex(o => o.OperationCode == code);

        if (index < 0)
            throw new ArgumentException($"工艺路线 {Code} 中没有工序 {code}", nameof(operationCode));

        return index == 0 ? null : _operations[index - 1];
    }
}
