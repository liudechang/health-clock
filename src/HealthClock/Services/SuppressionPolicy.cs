using HealthClock.Models;

namespace HealthClock.Services;

/// <summary>
/// 根据工作时间、全屏状态与空闲时长判断本次提醒是否应当跳过。
/// </summary>
public sealed class SuppressionPolicy
{
    /// <summary>
    /// 评估当前时刻是否应跳过提醒。
    /// </summary>
    /// <param name="settings">当前配置。</param>
    /// <param name="now">待评估的时间点。</param>
    /// <returns>跳过原因，可正常提醒时返回 <see cref="SuppressionReason.None"/>。</returns>
    public SuppressionReason Evaluate(AppSettings settings, DateTime now)
    {
        if (settings.WeekdayOnly
            && (now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday))
        {
            return SuppressionReason.Weekend;
        }

        if (settings.WorkHoursEnabled && !IsWithinWorkHours(settings, now))
        {
            return SuppressionReason.OutsideWorkHours;
        }

        if (settings.SkipWhenFullScreen && FullScreenDetector.IsFullScreenOrPresentationActive())
        {
            return SuppressionReason.FullScreen;
        }

        if (settings.SkipWhenIdle
            && IdleDetector.GetIdleTime() >= TimeSpan.FromMinutes(settings.IdleThresholdMinutes))
        {
            return SuppressionReason.Idle;
        }

        return SuppressionReason.None;
    }

    /// <summary>
    /// 判断时间点是否落在工作时段内，支持跨午夜时段。
    /// </summary>
    /// <param name="settings">当前配置。</param>
    /// <param name="now">待判断的时间点。</param>
    /// <returns>处于工作时段内时为真。</returns>
    private static bool IsWithinWorkHours(AppSettings settings, DateTime now)
    {
        var current = TimeOnly.FromDateTime(now);
        var start = settings.WorkStartTime;
        var end = settings.WorkEndTime;

        if (start == end)
        {
            return true;
        }

        if (start < end)
        {
            return current >= start && current < end;
        }

        return current >= start || current < end;
    }

    /// <summary>
    /// 将跳过原因转换为中文描述，用于日志与吐司提示。
    /// </summary>
    /// <param name="reason">跳过原因。</param>
    /// <returns>面向用户的中文描述。</returns>
    public static string Describe(SuppressionReason reason)
    {
        return reason switch
        {
            SuppressionReason.Weekend => "今天是休息日",
            SuppressionReason.OutsideWorkHours => "不在设定工作时段内",
            SuppressionReason.FullScreen => "处于全屏或演示状态",
            SuppressionReason.Idle => "长时间无操作，判定为离开座位",
            _ => "无需跳过"
        };
    }
}
