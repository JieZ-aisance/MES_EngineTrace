using System.Reflection;

namespace EngineTrace.Architecture.Tests;

// 分层规则（见 README）：Api → Application → Persistence → Domain，Domain 不依赖任何项目
// 只靠 csproj 挡不住越层：Api 通过 Application 能间接拿到 Persistence、EF Core、Npgsql，写了 using 照样能编译
// 所以用测试检查：编译器只把代码里真正用到的程序集写进引用列表，GetReferencedAssemblies 能准确反映"实际用了谁"
public class LayerDependencyTests
{
    private const string Api = "EngineTrace.Api";
    private const string Application = "EngineTrace.Application";
    private const string Persistence = "EngineTrace.Persistence";
    private const string Domain = "EngineTrace.Domain";

    private const string EfCore = "Microsoft.EntityFrameworkCore";
    private const string Npgsql = "Npgsql";
    private const string AspNetCore = "Microsoft.AspNetCore";

    // 每一层不允许引用的程序集（按名称前缀匹配，如 Microsoft.EntityFrameworkCore 也会匹配 Microsoft.EntityFrameworkCore.Relational）
    public static TheoryData<string, string[]> ForbiddenReferences => new()
    {
        // Domain：业务规则，不认识任何技术，也不认识其他层
        { Domain, [Api, Application, Persistence, EfCore, Npgsql, AspNetCore] },

        // Persistence：只认识 Domain 和数据库，不知道用例和 HTTP
        { Persistence, [Api, Application, AspNetCore] },

        // Application：编排用例，可以用 Persistence（n-tier，直接用 DbContext），
        // 但不认识数据库厂商（Npgsql 只在 Persistence 里），也不知道 HTTP
        { Application, [Api, Npgsql, AspNetCore] },

        // Api：只认识 Application，不碰数据库，也不碰 Domain
        // 异常由 Application 的 ErrorClassifier 分类，枚举用 Application.Contracts 里的同名枚举
        { Api, [Domain, Persistence, EfCore, Npgsql] },
    };

    [Theory]
    [MemberData(nameof(ForbiddenReferences))]
    public void Layer_DoesNotReference_ForbiddenAssemblies(string layer, string[] forbidden)
    {
        var references = Assembly.Load(layer).GetReferencedAssemblies().Select(a => a.Name!);

        var violations = references
            .Where(name => forbidden.Any(f => name == f || name.StartsWith(f + ".")))
            .Order()
            .ToList();

        Assert.True(violations.Count == 0, $"{layer} 越层引用了：{string.Join("、", violations)}");
    }

    // Application.Contracts 里的枚举和 Domain 的同名枚举按名称转换（EnumMapping），两边的值名称必须完全一致
    // 领域枚举加了新值而这里没同步，转换时会抛异常（500），这个测试提前发现
    public static TheoryData<string> ContractEnums => new()
    {
        "InspectionResult", "EngineBlockStatus", "RecordingMode", "ParameterType",
    };

    [Theory]
    [MemberData(nameof(ContractEnums))]
    public void ContractEnum_HasSameNames_AsDomainEnum(string enumName)
    {
        var contract = Assembly.Load(Application).GetType($"{Application}.Contracts.{enumName}", throwOnError: true)!;
        var domain = Assembly.Load(Domain).GetType($"{Domain}.{enumName}", throwOnError: true)!;

        Assert.Equal(Enum.GetNames(domain).Order(), Enum.GetNames(contract).Order());
    }
}
