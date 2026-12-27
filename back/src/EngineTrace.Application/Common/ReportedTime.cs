using EngineTrace.Domain;

namespace EngineTrace.Application.Common;

// 设备上报的时间（开工、完工）：没有上报时用服务器时间；上报了就以设备为准，但不能超过服务器时间加容差
// 放在 Application 而不是 Domain：要用到"现在几点"（TimeProvider），领域层不依赖时钟
internal static class ReportedTime
{
    // 设备和服务器的时钟不会完全一致，留一点余量，避免正常的小偏差被拒绝
    public static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public static DateTimeOffset Resolve(DateTimeOffset? reported, TimeProvider time, string paramName)
    {
        var now = time.GetUtcNow();
        if (reported is null)
            return now;

        if (reported.Value > now + ClockTolerance)
            throw new ValidationException(Error.Kind.InvalidTime,
                $"{paramName} {reported.Value} 晚于服务器时间 {now}（容差 {ClockTolerance.TotalMinutes} 分钟），请检查设备时钟");

        return reported.Value;
    }
}
