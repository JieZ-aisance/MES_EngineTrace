using EngineTrace.Domain;

namespace EngineTrace.Application.Routings.GetRoutings;

// 路线列表的一行：WorkOrderCount 是用这条路线的工单数（有工单在用的路线更不能改，只能发新版本）
public record RoutingSummaryDto(string Code, string Name, int OperationCount, int WorkOrderCount);

public record RoutingDetailDto(string Code, string Name, int WorkOrderCount, IReadOnlyList<RoutingOperationDto> Operations);

public record RoutingOperationDto(
    int Sequence,
    string OperationCode,
    string Name,
    RecordingMode RecordingMode,
    string? ProgramNumber,
    IReadOnlyList<ParameterSpecDto> Parameters);

public record ParameterSpecDto(string Name, ParameterType Type, string? Unit, decimal? LowerLimit, decimal? UpperLimit);
