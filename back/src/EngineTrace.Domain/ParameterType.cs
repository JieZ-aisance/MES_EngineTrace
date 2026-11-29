namespace EngineTrace.Domain;

// 对应 DomainAnalysis.md 术语表中的 ParameterType
public enum ParameterType
{
    Temperature,    // 温度 °C：OP50 清洗、OP90 预热
    Pressure,       // 压力 bar：OP50 清洗
    Duration,       // 时间 s / min：OP90 保持时间
    BoltTorque,     // 螺栓扭矩 N·m：OP70
    BoltAngle,      // 螺栓角度 °：OP70
    Dimension,      // 尺寸 mm：OP150
    Cleanliness,    // 清洁度 mg：OP140
    LeakRate,       // 泄漏值 cc/min：OP60、OP160
    BoreGrade       // 缸孔等级，字母 A / B / C，无单位，只记录：OP130（唯一用文本值上报的类型）
}
