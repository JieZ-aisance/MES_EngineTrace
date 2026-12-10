namespace EngineTrace.Web.Services;

// 前端看到的 MES 数据：和 API 的 JSON 一一对应
// 前端只通过 HTTP 调 API，不引用后端项目，所以这里单独定义；枚举按字符串接收（"OnHold"、"NG"），只用来显示

public record ProductionSummary(
    DateTimeOffset? From,
    DateTimeOffset? To,
    CurrentStatus Current,
    PeriodOutput Period,
    IReadOnlyList<OperationStat> Operations,
    IReadOnlyList<NgParameter> TopNgParameters);

public record CurrentStatus(int Total, int InProduction, int OnHold, int Scrapped, int ReadyForAssembly);

public record PeriodOutput(int Started, int Completed, int Scrapped, decimal? YieldRate);

public record OperationStat(string OperationCode, int Completed, int Ng, decimal? NgRate);

public record NgParameter(string OperationCode, string ParameterName, string Type, int NgCount);

public record WorkOrderProgress(
    string OrderNumber,
    string ProductModel,
    string RoutingCode,
    int PlannedQuantity,
    int ReleasedQuantity,
    int RemainingQuantity,
    int InProduction,
    int OnHold,
    int Scrapped,
    int Completed);

public record EngineBlockSummary(
    string SerialNumber,
    string CastingBatchNumber,
    string Status,
    string WorkOrderNumber,
    int CompletedOperations,
    string? LastOperationCode,
    string? LastOperationResult,
    DateTimeOffset? LastActivityAt);

public record EngineBlockTrace(
    string SerialNumber,
    string CastingBatchNumber,
    string Status,
    string WorkOrderNumber,
    string ProductModel,
    string RoutingCode,
    string? RackNumber,
    Person? ScrappedBy,
    DateTimeOffset? ScrappedAt,
    IReadOnlyList<OperationTrace> Operations);

public record OperationTrace(
    int Sequence,
    string OperationCode,
    string OperationName,
    string RecordingMode,
    Equipment Equipment,
    Person Employee,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    string? Result,
    IReadOnlyList<ParameterTrace> Parameters);

public record ParameterTrace(
    string Name,
    string Type,
    decimal? Value,
    string? TextValue,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit,
    string? Result);

public record Equipment(string Code, string Name);

public record Person(string EmployeeNumber, string GivenName, string FamilyName)
{
    public override string ToString() => $"{EmployeeNumber} {GivenName} {FamilyName}";
}

// 写操作的结果：成功，或者 MES 拒绝的原因（ProblemDetails 里的 detail）
public record CommandResult(bool Success, string? Error)
{
    public static readonly CommandResult Ok = new(true, null);
}

// 刀具管理插件（Phase 2）的数据；没装插件时接口返回 404
public record ToolInfo(
    string ToolCode,
    string EquipmentCode,
    string Description,
    int LifeLimit,
    int UsedCount,
    int Remaining,
    bool WornOut,
    DateTimeOffset InstalledAt);

public record ToolUsage(string ToolCode, string SerialNumber, string OperationCode, string EquipmentCode, DateTimeOffset UsedAt);

public record ToolChange(string ToolCode, string EmployeeNumber, int UsedCountBefore, DateTimeOffset ChangedAt);

// 工艺路线（MES 工艺主数据）
public record RoutingSummary(string Code, string Name, int OperationCount, int WorkOrderCount);

public record RoutingDetail(string Code, string Name, int WorkOrderCount, IReadOnlyList<RoutingOperationInfo> Operations);

public record RoutingOperationInfo(
    int Sequence,
    string OperationCode,
    string Name,
    string RecordingMode,
    string? ProgramNumber,
    IReadOnlyList<ParameterSpecInfo> Parameters);

public record ParameterSpecInfo(string Name, string Type, string? Unit, decimal? LowerLimit, decimal? UpperLimit);
