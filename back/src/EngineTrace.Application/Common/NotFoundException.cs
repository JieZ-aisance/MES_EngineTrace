namespace EngineTrace.Application.Common;

// 请求引用的对象不存在：如工单号、SN 查不到
// Api 层捕获后返回 404
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
