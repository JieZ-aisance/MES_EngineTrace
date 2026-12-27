namespace EngineTrace.Application.EngineBlocks.ReleaseEngineBlock;

// F8：OP180 放行，记录料架号
// 前提：路线上全部工序（含 OP180 扫码本身）都已合格完工；放行后状态变为可交付装配
public record ReleaseEngineBlockCommand(
    string SerialNumber,   // 缸体 SN
    string RackNumber);    // 料架号：缸体放上哪个料架送去装配
