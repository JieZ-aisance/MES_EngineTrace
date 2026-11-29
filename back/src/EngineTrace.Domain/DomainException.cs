namespace EngineTrace.Domain;

// 业务规则拒绝：如挂起件开工、跳序、非质检员报废
// 和程序 bug 区分开，Api 层捕获后返回 4xx，而不是 500
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
