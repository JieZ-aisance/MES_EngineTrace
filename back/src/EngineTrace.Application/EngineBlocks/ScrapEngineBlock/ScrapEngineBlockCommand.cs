namespace EngineTrace.Application.EngineBlocks.ScrapEngineBlock;

// F7：质检员处置挂起件，判定报废（Phase 1 挂起件只能报废，返修和让步放行在 Phase 2）
public record ScrapEngineBlockCommand(
    string SerialNumber,          // 缸体 SN，必须处于挂起状态
    string EmployeeNumber);       // 质检员工号：只有质检员能判报废，记录下来用于追溯
                                  // 没有判定时间：报废是质检员在系统里操作的那一刻，用服务器时间
