namespace EngineTrace.Domain;

public class Equipment : Entity
{
    // 设备编号：车间里贴在设备上、履历里显示的业务编号，如 "LT-01"，创建后不可修改
    public string Code { get; private set; } = null!;

    // 设备名称：如 "中间试漏机"
    public string Name { get; private set; } = null!;

    public EquipmentType Type { get; private set; }

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private Equipment() { }

    public Equipment(string code, string name, EquipmentType type)
    {
        Code = Guard.NotEmpty(code, nameof(code));
        Name = Guard.NotEmpty(name, nameof(name));
        Type = Guard.Defined(type, nameof(type));
    }
}
