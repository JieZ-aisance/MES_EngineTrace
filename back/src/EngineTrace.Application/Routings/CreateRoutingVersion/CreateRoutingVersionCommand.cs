namespace EngineTrace.Application.Routings.CreateRoutingVersion;

// 按新的工序顺序，从已有路线发一个新版本（前端拖动工序排序后提交）
// SourceCode 来自 URL；NewName 不填时沿用原路线名称
public record CreateRoutingVersionCommand(
    string SourceCode,
    string NewCode,
    string? NewName,
    IReadOnlyList<string> OperationOrder);
