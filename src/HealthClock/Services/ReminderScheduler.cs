using HealthClock.Models;

namespace HealthClock.Services;

/// <summary>
/// 提醒调度器，负责计时、免打扰判定与到期事件派发。
/// </summary>
public sealed class ReminderScheduler : IDisposable
{
    private const int TickIntervalMilliseconds = 10000;
    private const int RetryAfterSuppressionMinutes = 5;

    private readonly SettingsStore _settingsStore;
    private readonly SuppressionPolicy _suppressionPolicy;
    private readonly System.Windows.Forms.Timer _timer;
    private DateTime _nextDueAt;
    private bool _paused;
    private bool _awaitingResponse;
    private bool _disposed;

    /// <summary>
    /// 提醒到期且未被跳过时触发，订阅方负责弹出提醒卡片。
    /// </summary>
    public event EventHandler? ReminderDue;

    /// <summary>
    /// 下次提醒的预定时间。
    /// </summary>
    public DateTime NextDueAt => _nextDueAt;

    /// <summary>
    /// 是否处于暂停状态。
    /// </summary>
    public bool IsPaused => _paused;

    /// <summary>
    /// 是否正在等待用户处理上一次提醒。
    /// </summary>
    public bool IsAwaitingResponse => _awaitingResponse;

    /// <summary>
    /// 创建调度器并初始化计时器。
    /// </summary>
    /// <param name="settingsStore">配置存储实例。</param>
    /// <param name="suppressionPolicy">免打扰判定策略。</param>
    public ReminderScheduler(SettingsStore settingsStore, SuppressionPolicy suppressionPolicy)
    {
        _settingsStore = settingsStore;
        _suppressionPolicy = suppressionPolicy;
        _timer = new System.Windows.Forms.Timer
        {
            Interval = TickIntervalMilliseconds
        };
        _timer.Tick += OnTimerTick;
    }

    /// <summary>
    /// 启动调度，按当前间隔设置首次提醒时间。
    /// </summary>
    public void Start()
    {
        _paused = false;
        _awaitingResponse = false;
        _nextDueAt = DateTime.Now.AddMinutes(_settingsStore.Current.IntervalMinutes);
        _timer.Start();
        AppLogger.Info($"提醒调度已启动，下次提醒时间 {_nextDueAt:yyyy-MM-dd HH:mm:ss}");
    }

    /// <summary>
    /// 以当前时刻为起点重新计算下一次提醒，用于应用设置变更。
    /// </summary>
    public void ResetSchedule()
    {
        _awaitingResponse = false;
        _nextDueAt = DateTime.Now.AddMinutes(_settingsStore.Current.IntervalMinutes);
        if (!_paused)
        {
            _timer.Start();
        }
    }

    /// <summary>
    /// 暂停或恢复提醒。
    /// </summary>
    /// <param name="paused">为真则暂停，为假则恢复并按完整间隔重新计时。</param>
    public void SetPaused(bool paused)
    {
        _paused = paused;
        if (paused)
        {
            _timer.Stop();
            AppLogger.Info("提醒已暂停");
            return;
        }

        AppLogger.Info("提醒已恢复");
        ResetSchedule();
    }

    /// <summary>
    /// 进入休息状态并暂停计时，直到休息结束。
    /// </summary>
    public void BeginRest()
    {
        _awaitingResponse = true;
        _timer.Stop();
    }

    /// <summary>
    /// 将下一次提醒顺延设定的推迟分钟数。
    /// </summary>
    public void Postpone()
    {
        _awaitingResponse = false;
        _nextDueAt = DateTime.Now.AddMinutes(_settingsStore.Current.PostponeMinutes);
        RestartTimerIfActive();
    }

    /// <summary>
    /// 休息完成后重新开始完整周期的计时。
    /// </summary>
    public void CompleteRest()
    {
        _awaitingResponse = false;
        _nextDueAt = DateTime.Now.AddMinutes(_settingsStore.Current.IntervalMinutes);
        RestartTimerIfActive();
    }

    /// <summary>
    /// 跳过本次提醒，重新开始完整周期的计时。
    /// </summary>
    public void Skip()
    {
        _awaitingResponse = false;
        _nextDueAt = DateTime.Now.AddMinutes(_settingsStore.Current.IntervalMinutes);
        RestartTimerIfActive();
    }

    /// <summary>
    /// 在未暂停时启动计时器。
    /// </summary>
    private void RestartTimerIfActive()
    {
        if (!_paused)
        {
            _timer.Start();
        }
    }

    /// <summary>
    /// 计时器回调，判断是否到达提醒时间并执行免打扰检查。
    /// </summary>
    /// <param name="sender">计时器实例。</param>
    /// <param name="e">事件参数。</param>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_paused || _awaitingResponse || DateTime.Now < _nextDueAt)
        {
            return;
        }

        var now = DateTime.Now;
        var reason = _suppressionPolicy.Evaluate(_settingsStore.Current, now);
        if (reason != SuppressionReason.None)
        {
            _nextDueAt = now.AddMinutes(RetryAfterSuppressionMinutes);
            AppLogger.Info($"跳过本次提醒：{SuppressionPolicy.Describe(reason)}，{RetryAfterSuppressionMinutes} 分钟后重新检查");
            return;
        }

        _awaitingResponse = true;
        _timer.Stop();

        try
        {
            ReminderDue?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            AppLogger.Error("弹出提醒时发生异常，已跳过本次提醒", ex);
            Skip();
        }
    }

    /// <summary>
    /// 释放计时器资源。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _timer.Dispose();
    }
}
