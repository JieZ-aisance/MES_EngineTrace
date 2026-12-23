namespace EngineTrace.Domain;

public class Equipment : Entity
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int CodeMaxLength = 50;
    public const int NameMaxLength = 100;

    // 设备编号：车间里贴在设备上、履历里显示的业务编号，如 "LT-01"，创建后不可修改
    public string Code { get; private set; } = null!;

    // 设备名称：如 "中间试漏机"
    public string Name { get; private set; } = null!;

    public EquipmentType Type { get; private set; }

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private Equipment() { }

    public Equipment(string code, string name, EquipmentType type)
    {
        Code = Error.NotEmpty(code, CodeMaxLength, nameof(code));
        Name = Error.NotEmpty(name, NameMaxLength, nameof(name));
        Type = Error.Defined(type, nameof(type));
    }
}
