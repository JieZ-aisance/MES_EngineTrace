namespace EngineTrace.Application.Contracts;

// 领域枚举 ↔ Application 枚举：按名称转换（两边的值名称完全相同，见 Enums.cs）
// 不按数值转换：两边的顺序哪怕不小心排错了，按名称也不会转错
// 用扩展方法：Handler 同时用到两边的同名枚举，写成 x.ToContract() 就不用写类型名，不会有歧义
internal static class EnumMapping
{
    // Domain → Application（返回给 Api）
    public static InspectionResult ToContract(this Domain.InspectionResult value) => Map<InspectionResult>(value);
    public static InspectionResult? ToContract(this Domain.InspectionResult? value) => MapOrNull<InspectionResult>(value);
    public static EngineBlockStatus ToContract(this Domain.EngineBlockStatus value) => Map<EngineBlockStatus>(value);
    public static RecordingMode ToContract(this Domain.RecordingMode value) => Map<RecordingMode>(value);
    public static ParameterType ToContract(this Domain.ParameterType value) => Map<ParameterType>(value);

    // Application → Domain（Api 传进来的请求）
    public static Domain.InspectionResult? ToDomain(this InspectionResult? value) => MapOrNull<Domain.InspectionResult>(value);

    private static TTarget Map<TTarget>(Enum source) where TTarget : struct, Enum =>
        Enum.TryParse<TTarget>(source.ToString(), out var target)
            ? target
            // 名称对不上说明两边没有同步，是程序 bug（500），不是调用方的错
            : throw new InvalidOperationException(
                $"{source.GetType().Name}.{source} 在 {typeof(TTarget).FullName} 中没有对应的值");

    // 未完工的工序结果、只记录不判定的参数结果、非人工判定工序的 ManualResult 都是 null
    private static TTarget? MapOrNull<TTarget>(Enum? source) where TTarget : struct, Enum =>
        source is null ? null : Map<TTarget>(source);
}
