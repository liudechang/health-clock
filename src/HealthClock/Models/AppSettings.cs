namespace HealthClock.Models;

/// <summary>
/// 应用的全部可持久化配置。
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// 提醒间隔，单位为分钟。
    /// </summary>
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>
    /// 每次休息的时长，单位为分钟。
    /// </summary>
    public int RestMinutes { get; set; } = 5;

    /// <summary>
    /// 选择推迟时顺延的分钟数。
    /// </summary>
    public int PostponeMinutes { get; set; } = 10;

    /// <summary>
    /// 是否在提醒时播放系统提示音。
    /// </summary>
    public bool SoundEnabled { get; set; } = true;

    /// <summary>
    /// 是否随 Windows 登录自动启动。
    /// </summary>
    public bool AutoStartEnabled { get; set; } = true;

    /// <summary>
    /// 是否只在设定的工作时段内提醒。
    /// </summary>
    public bool WorkHoursEnabled { get; set; } = true;

    /// <summary>
    /// 工作时段开始时间。
    /// </summary>
    public TimeOnly WorkStartTime { get; set; } = new TimeOnly(9, 0);

    /// <summary>
    /// 工作时段结束时间，允许早于开始时间以表示跨午夜。
    /// </summary>
    public TimeOnly WorkEndTime { get; set; } = new TimeOnly(18, 0);

    /// <summary>
    /// 是否仅在周一至周五提醒。
    /// </summary>
    public bool WeekdayOnly { get; set; } = true;

    /// <summary>
    /// 全屏或演示状态下是否自动跳过本次提醒。
    /// </summary>
    public bool SkipWhenFullScreen { get; set; } = true;

    /// <summary>
    /// 长时间无操作时是否自动跳过本次提醒。
    /// </summary>
    public bool SkipWhenIdle { get; set; } = true;

    /// <summary>
    /// 判定用户离开座位的空闲分钟数。
    /// </summary>
    public int IdleThresholdMinutes { get; set; } = 10;

    /// <summary>
    /// 休息活动清单。
    /// </summary>
    public List<ActivityItem> Activities { get; set; } = new();

    /// <summary>
    /// 创建当前配置的深拷贝，供设置窗口编辑时使用。
    /// </summary>
    /// <returns>内容一致但互不影响的配置实例。</returns>
    public AppSettings Clone()
    {
        return new AppSettings
        {
            IntervalMinutes = IntervalMinutes,
            RestMinutes = RestMinutes,
            PostponeMinutes = PostponeMinutes,
            SoundEnabled = SoundEnabled,
            AutoStartEnabled = AutoStartEnabled,
            WorkHoursEnabled = WorkHoursEnabled,
            WorkStartTime = WorkStartTime,
            WorkEndTime = WorkEndTime,
            WeekdayOnly = WeekdayOnly,
            SkipWhenFullScreen = SkipWhenFullScreen,
            SkipWhenIdle = SkipWhenIdle,
            IdleThresholdMinutes = IdleThresholdMinutes,
            Activities = Activities.ConvertAll(activity => activity.Clone())
        };
    }

    /// <summary>
    /// 获取全部启用的活动。
    /// </summary>
    /// <returns>启用状态的活动集合，可能为空。</returns>
    public IReadOnlyList<ActivityItem> GetEnabledActivities()
    {
        return Activities.FindAll(activity => activity.Enabled);
    }

    /// <summary>
    /// 将配置中的数值约束到合理区间，避免手工编辑配置文件造成异常。
    /// </summary>
    public void Normalize()
    {
        IntervalMinutes = Math.Clamp(IntervalMinutes, 5, 480);
        RestMinutes = Math.Clamp(RestMinutes, 1, 60);
        PostponeMinutes = Math.Clamp(PostponeMinutes, 1, 120);
        IdleThresholdMinutes = Math.Clamp(IdleThresholdMinutes, 1, 180);
        Activities ??= new List<ActivityItem>();
    }
}
