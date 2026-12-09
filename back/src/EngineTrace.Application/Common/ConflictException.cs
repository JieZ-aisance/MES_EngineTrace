namespace EngineTrace.Application.Common;

// 和数据库里已有的数据冲突：如 SN 重复、两个请求同时修改同一张工单
// Api 层捕获后返回 409
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
