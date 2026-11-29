namespace EngineTrace.Domain;

// 对应 MachiningLine.md 工序表的"类型"列，每种类型列出 Phase 1 中用到它的工序
public enum EquipmentType
{
    MachiningCenter,    // CNC 加工中心：OP10–40、OP100–120（OP10 含激光打码）
    Washer,             // 清洗机：OP50、OP140
    LeakTester,         // 试漏机：OP60、OP160（OP160 含堵塞压装）
    TighteningMachine,  // 多轴拧紧机：OP70
    RougheningMachine,  // 缸孔粗化专机：OP80
    CoatingMachine,     // 缸孔喷涂设备：OP90（含预热、冷却）
    HoningMachine,      // 珩磨机：OP130
    MeasuringStation,   // 自动测量站：OP150
    InspectionStation,  // 裂纹检测 / 目视检查台：OP170
    ScanStation         // 最终扫码站：OP180
}
