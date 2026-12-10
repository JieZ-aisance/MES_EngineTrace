using EngineTrace.Domain;

namespace EngineTrace.Application.EngineBlocks.GetEngineBlocks;

// 缸体列表（Query）：按状态、工单筛选，最近有动作的排在前面
// 典型用途：质检员看"挂起待处置"的缸体（Status = OnHold）；前端缸体列表页
public record GetEngineBlocksQuery(
    EngineBlockStatus? Status = null,
    string? WorkOrderNumber = null,
    int Take = 100);              // 最多返回多少条，上限 500

// 列表里的一行：只放概要，完整履历用 GET /engine-blocks/{sn}/trace
public record EngineBlockSummaryDto(
    string SerialNumber,
    string CastingBatchNumber,
    EngineBlockStatus Status,
    string WorkOrderNumber,
    int CompletedOperations,           // 已完工的工序数
    string? LastOperationCode,         // 最近一道工序（开工时间最晚的）
    InspectionResult? LastOperationResult,   // 最近一道工序的结果；未完工为 null
    DateTimeOffset? LastActivityAt);   // 最近一次开工 / 完工时间；还没开工过为 null
