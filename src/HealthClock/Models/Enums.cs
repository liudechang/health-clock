namespace HealthClock.Models;

/// <summary>
/// 提醒被跳过的原因，用于日志记录与托盘提示。
/// </summary>
public enum SuppressionReason
{
    /// <summary>
    /// 无需跳过，可以正常提醒。
    /// </summary>
    None = 0,

    /// <summary>
    /// 当前时间不在设定的工作时段内。
    /// </summary>
    OutsideWorkHours = 1,

    /// <summary>
    /// 今天是设定的休息日。
    /// </summary>
    Weekend = 2,

    /// <summary>
    /// 前台窗口处于全屏、演示或忙碌状态。
    /// </summary>
    FullScreen = 3,

    /// <summary>
    /// 用户长时间无键鼠输入，判定为离开座位。
    /// </summary>
    Idle = 4
}

/// <summary>
/// 用户对一次提醒的处理动作，用于今日统计。
/// </summary>
public enum ReminderAction
{
    /// <summary>
    /// 开始休息。
    /// </summary>
    RestStarted = 1,

    /// <summary>
    /// 推迟提醒。
    /// </summary>
    Postponed = 2,

    /// <summary>
    /// 跳过本次提醒。
    /// </summary>
    Skipped = 3,

    /// <summary>
    /// 完成一次休息。
    /// </summary>
    RestCompleted = 4,

    /// <summary>
    /// 弹出一次提醒。
    /// </summary>
    Shown = 5
}
