namespace EngineTrace.Domain;

public enum EngineBlockStatus
{
    InProduction,       // 生产中：OP10 生成 SN 后的正常状态
    OnHold,             // 挂起：任一检验项 NG，不能流到下一道
    Scrapped,           // 报废：质检员处置挂起件的结果（Phase 1 唯一处置方式）
    ReadyForAssembly    // 可交付装配：OP180 放行后
}
