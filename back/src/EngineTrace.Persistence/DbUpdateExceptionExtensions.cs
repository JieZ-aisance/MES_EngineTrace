using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EngineTrace.Persistence;

// 把数据库厂商的错误码翻译成业务能理解的判断，只放在 Persistence：
// Application 只问"是不是唯一约束冲突"，不需要知道 PostgreSQL 的错误码是 23505；换数据库时只改这里
public static class DbUpdateExceptionExtensions
{
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
