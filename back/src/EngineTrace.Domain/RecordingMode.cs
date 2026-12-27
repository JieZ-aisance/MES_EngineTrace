namespace EngineTrace.Domain;

// 工序的记录方式：对应 DomainAnalysis.md 2.1 ② "代码只区分下面几种记录方式"
// 决定完工时必须上报什么
public enum RecordingMode
{
    // 只记履历（设备、人员、时间），不上报参数：OP10、OP20–40、OP80、OP100–120、OP140、OP180
    HistoryOnly,

    // 测量值 + 上下限判定，至少一个参数，且每个参数都必须带上下限：OP60、OP70、OP150、OP160
    Measurement,

    // 工艺参数，至少一个参数，只记录不判定：OP50、OP90、OP130
    ParameterRecording,

    // 人工判定，质检员必须给出 OK / NG：OP170
    ManualJudgment
}
