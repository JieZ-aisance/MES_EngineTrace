namespace EngineTrace.Domain;

public class Employee : Entity
{
    // 工号：Phase 1 不做登录，操作工开工完工时只填工号，履历里也按工号显示，创建后不可修改
    public string EmployeeNumber { get; private set; } = null!;

    // 姓名：履历页面显示用
    public string Name { get; private set; } = null!;

    public EmployeeRole Role { get; private set; }

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private Employee() { }

    public Employee(string employeeNumber, string name, EmployeeRole role)
    {
        EmployeeNumber = Guard.NotEmpty(employeeNumber, nameof(employeeNumber));
        Name = Guard.NotEmpty(name, nameof(name));
        Role = Guard.Defined(role, nameof(role));
    }

    // F7：只有质检员能处置挂起件（判定报废），由 EngineBlock.Scrap 检查
    public bool CanDisposeHeldBlock => Role == EmployeeRole.Inspector;
}
