namespace EngineTrace.Domain;

public class Employee : Entity
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int EmployeeNumberMaxLength = 50;
    public const int GivenNameMaxLength = 100;
    public const int FamilyNameMaxLength = 100;

    // 工号：Phase 1 不做登录，操作工开工完工时只填工号，履历里也按工号显示，创建后不可修改
    public string EmployeeNumber { get; private set; } = null!;

    // 姓名：履历页面显示用
    public string GivenName { get; private set; } = null!;
    
    public string FamilyName { get; private set; } = null!;
    

    public EmployeeRole Role { get; private set; }

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private Employee() { }

    public Employee(string employeeNumber, string givenName, string familyName, EmployeeRole role)
    {
        EmployeeNumber = Error.NotEmpty(employeeNumber, EmployeeNumberMaxLength, nameof(employeeNumber));
        GivenName = Error.NotEmpty(givenName, GivenNameMaxLength, nameof(givenName));
        FamilyName = Error.NotEmpty(familyName, FamilyNameMaxLength, nameof(familyName));
        Role = Error.Defined(role, nameof(role));
    }

    // F7：只有质检员能处置挂起件（判定报废），由 EngineBlock.Scrap 检查
    public bool CanDisposeHeldBlock => Role == EmployeeRole.Inspector;

    // 人工判定工序（OP170 裂纹检测、目视检查）给出 OK / NG 属于质量判定，只有质检员能做，由 EngineBlock.StartOperation 检查
    public bool CanPerformManualJudgment => Role == EmployeeRole.Inspector;
}
