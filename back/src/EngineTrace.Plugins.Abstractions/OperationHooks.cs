namespace EngineTrace.Plugins.Abstractions;

// MES 流程里给插件留的接入点（钩子）。插件在 ConfigureServices 里注册实现即可，可以注册多个
// 钩子只拿到业务编号（SN、工序、设备编号、工号），不拿 MES 的领域对象：插件和 MES 内部模型解耦

// 开工检查：MES 自己的规则（状态、防跳序、角色…）都通过之后、保存之前调用
// 不允许开工时抛 PluginRejectionException，MES 返回 422，这次开工不会被记录
// 例：刀具管理插件检查这台设备上的刀具有没有到寿命
public interface IOperationStartGuard
{
    Task CheckAsync(OperationStartContext context, CancellationToken ct);
}

// 完工通知：完工记录保存成功之后调用。此时完工已经生效，插件出错不会撤销完工，只记日志
// 例：刀具管理插件给这台设备上的刀具计数、记录这块缸体用了哪些刀
public interface IOperationCompletedObserver
{
    Task OnCompletedAsync(OperationCompletedContext context, CancellationToken ct);
}

public sealed record OperationStartContext(
    string SerialNumber,
    string OperationCode,
    string EquipmentCode,
    string EmployeeNumber,
    DateTimeOffset StartedAt);

public sealed record OperationCompletedContext(
    string SerialNumber,
    string OperationCode,
    string EquipmentCode,
    string EmployeeNumber,
    DateTimeOffset EndedAt,
    bool Passed);         // 工序结果是否 OK

// 插件拒绝开工：Message 是给现场看的原因（如"刀具 T01 寿命已到，请换刀"），MES 原样返回（422）
public sealed class PluginRejectionException(string pluginName, string message) : Exception(message)
{
    public string PluginName { get; } = pluginName;
}
