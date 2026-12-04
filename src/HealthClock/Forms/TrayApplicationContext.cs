using System.ComponentModel;
using HealthClock.Models;
using HealthClock.Services;

namespace HealthClock.Forms;

/// <summary>
/// 托盘应用上下文，管理托盘图标、右键菜单、提醒窗口与设置窗口的生命周期。
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore;
    private readonly AppStatistics _statistics;
    private readonly ReminderScheduler _scheduler;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly Control _dispatcher = new();
    private readonly System.Windows.Forms.Timer _statusTimer;
    private readonly Icon _appIcon;
    private readonly ToolStripMenuItem _statusItem = new();
    private readonly ToolStripMenuItem _statsItem = new();
    private readonly ToolStripMenuItem _startRestItem = new();
    private readonly ToolStripMenuItem _postponeItem = new();
    private readonly ToolStripMenuItem _pauseItem = new();
    private readonly ToolStripMenuItem _settingsItem = new();
    private readonly ToolStripMenuItem _autoStartItem = new();

    private ReminderForm? _reminderForm;
    private SettingsForm? _settingsForm;
    private string? _startupRegistrationError;
    private bool _exiting;

    /// <summary>
    /// 创建托盘上下文并启动提醒调度。
    /// </summary>
    public TrayApplicationContext()
    {
        _settingsStore = SettingsStore.Instance;
        _statistics = AppStatistics.Load();
        _scheduler = new ReminderScheduler(_settingsStore, new SuppressionPolicy());
        _scheduler.ReminderDue += OnReminderDue;

        _ = _dispatcher.Handle;

        _appIcon = AppIconProvider.Load();
        _menu = BuildMenu();

        _notifyIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "健康呵护闹钟",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _notifyIcon.DoubleClick += (_, _) => OpenSettings();

        _menu.Opening += OnMenuOpening;

        _statusTimer = new System.Windows.Forms.Timer
        {
            Interval = 30000
        };
        _statusTimer.Tick += OnStatusTimerTick;
        _statusTimer.Start();

        EnsureStartupRegistration();
        _scheduler.Start();
        UpdateTrayState();
        ShowStartupTip();
    }

    /// <summary>
    /// 组装托盘右键菜单。
    /// </summary>
    /// <returns>已绑定事件的右键菜单。</returns>
    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = Theme.BodyFont
        };

        _statusItem.Enabled = false;
        _statsItem.Enabled = false;

        _startRestItem.Text = "立即开始休息";
        _startRestItem.Click += (_, _) => ShowReminder(true, false);

        _postponeItem.Click += OnPostponeMenuItemClick;

        _pauseItem.CheckOnClick = true;
        _pauseItem.Click += OnPauseMenuItemClick;

        _settingsItem.Text = "设置...";
        _settingsItem.Click += (_, _) => OpenSettings();

        _autoStartItem.Text = "开机自动启动";
        _autoStartItem.CheckOnClick = true;
        _autoStartItem.Click += OnAutoStartMenuItemClick;

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitApplication();

        menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            _statsItem,
            new ToolStripSeparator(),
            _startRestItem,
            _postponeItem,
            _pauseItem,
            new ToolStripSeparator(),
            _settingsItem,
            _autoStartItem,
            new ToolStripSeparator(),
            exitItem
        });

        return menu;
    }

    /// <summary>
    /// 菜单展开前刷新状态文本与勾选状态，保证显示实时数据。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">取消事件参数。</param>
    private void OnMenuOpening(object? sender, CancelEventArgs e)
    {
        _statusItem.Text = _scheduler.IsPaused
            ? "提醒已暂停"
            : $"下次提醒：{_scheduler.NextDueAt:HH:mm}";
        _statsItem.Text = _statistics.ToSummary();
        _pauseItem.Checked = _scheduler.IsPaused;
        _pauseItem.Text = _scheduler.IsPaused ? "恢复提醒" : "暂停提醒";
        _autoStartItem.Checked = StartupRegistrar.IsEnabled();
        _postponeItem.Text = $"推迟 {_settingsStore.Current.PostponeMinutes} 分钟";
        _postponeItem.Enabled = !_scheduler.IsPaused;
    }

    /// <summary>
    /// 定时刷新托盘提示文字中的下次提醒时间。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnStatusTimerTick(object? sender, EventArgs e)
    {
        UpdateTrayState();
    }

    /// <summary>
    /// 更新托盘图标的悬停提示。
    /// </summary>
    private void UpdateTrayState()
    {
        _notifyIcon.Text = _scheduler.IsPaused
            ? "健康呵护闹钟 · 已暂停"
            : $"健康呵护闹钟 · 下次 {_scheduler.NextDueAt:HH:mm}";
    }

    /// <summary>
    /// 调度器到期时弹出提醒卡片。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnReminderDue(object? sender, EventArgs e)
    {
        ShowReminder(false, true);
    }

    /// <summary>
    /// 显示提醒窗口，若已存在则置于最前。
    /// </summary>
    /// <param name="startRestImmediately">是否直接进入休息状态。</param>
    /// <param name="countAsReminder">是否计入今日提醒次数。</param>
    private void ShowReminder(bool startRestImmediately, bool countAsReminder)
    {
        if (_exiting)
        {
            return;
        }

        if (_reminderForm is { IsDisposed: false })
        {
            _reminderForm.BringToFront();
            return;
        }

        if (countAsReminder)
        {
            _statistics.Record(ReminderAction.Shown);
        }

        ReminderForm form;
        try
        {
            form = new ReminderForm(_settingsStore.Current, startRestImmediately);
        }
        catch (Exception ex)
        {
            AppLogger.Error("创建提醒窗口失败，已跳过本次提醒", ex);
            _scheduler.Skip();
            return;
        }

        form.RestStarted += OnRestStarted;
        form.RestCompleted += OnRestCompleted;
        form.Postponed += OnReminderPostponed;
        form.Skipped += OnReminderSkipped;
        form.FormClosed += (_, _) => _reminderForm = null;

        _reminderForm = form;

        try
        {
            form.Show();
        }
        catch (Exception ex)
        {
            AppLogger.Error("显示提醒窗口失败，已跳过本次提醒", ex);
            _reminderForm = null;
            form.Dispose();
            _scheduler.Skip();
        }
    }

    /// <summary>
    /// 开始休息时暂停调度计时。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnRestStarted(object? sender, EventArgs e)
    {
        _scheduler.BeginRest();
        UpdateTrayState();
    }

    /// <summary>
    /// 休息结束后重新开始完整周期。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnRestCompleted(object? sender, EventArgs e)
    {
        _scheduler.CompleteRest();
        _statistics.Record(ReminderAction.RestCompleted);
        UpdateTrayState();
    }

    /// <summary>
    /// 用户推迟提醒时记录并顺延下次提醒。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnReminderPostponed(object? sender, EventArgs e)
    {
        _scheduler.Postpone();
        _statistics.Record(ReminderAction.Postponed);
        UpdateTrayState();
    }

    /// <summary>
    /// 用户跳过提醒时记录并重开周期。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnReminderSkipped(object? sender, EventArgs e)
    {
        _scheduler.Skip();
        _statistics.Record(ReminderAction.Skipped);
        UpdateTrayState();
    }

    /// <summary>
    /// 托盘菜单推迟操作的统一处理。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnPostponeMenuItemClick(object? sender, EventArgs e)
    {
        _scheduler.Postpone();
        _statistics.Record(ReminderAction.Postponed);
        UpdateTrayState();
        _notifyIcon.ShowBalloonTip(
            2500,
            "健康呵护闹钟",
            $"已推迟 {_settingsStore.Current.PostponeMinutes} 分钟",
            ToolTipIcon.Info);
    }

    /// <summary>
    /// 托盘菜单暂停与恢复操作。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnPauseMenuItemClick(object? sender, EventArgs e)
    {
        _scheduler.SetPaused(_pauseItem.Checked);
        UpdateTrayState();
    }

    /// <summary>
    /// 托盘菜单开机自启动开关，失败时回滚勾选状态并提示。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnAutoStartMenuItemClick(object? sender, EventArgs e)
    {
        var desired = _autoStartItem.Checked;
        if (!StartupRegistrar.TrySetEnabled(desired, out var error))
        {
            _autoStartItem.Checked = !desired;
            MessageBox.Show(
                $"设置开机自启动失败：{error}",
                "健康呵护闹钟",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _settingsStore.Current.AutoStartEnabled = desired;
        try
        {
            _settingsStore.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"保存配置失败：{ex.Message}",
                "健康呵护闹钟",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 打开设置窗口，已打开时置于最前。
    /// </summary>
    private void OpenSettings()
    {
        if (_exiting)
        {
            return;
        }

        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.Activate();
            return;
        }

        var form = new SettingsForm(_settingsStore.Current);
        form.Saved += (_, _) =>
        {
            _scheduler.ResetSchedule();
            UpdateTrayState();
        };
        form.FormClosed += (_, _) => _settingsForm = null;

        _settingsForm = form;

        try
        {
            form.Show();
            form.Activate();
        }
        catch (Exception ex)
        {
            AppLogger.Error("打开设置窗口失败", ex);
            _settingsForm = null;
            form.Dispose();
            MessageBox.Show(
                $"打开设置窗口失败：{ex.Message}",
                "健康呵护闹钟",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 供第二个实例调用的激活入口，通过隐藏控件回到界面线程执行。
    /// </summary>
    public void ActivateFromExternalInstance()
    {
        if (_exiting || _dispatcher.IsDisposed || !_dispatcher.IsHandleCreated)
        {
            return;
        }

        try
        {
            _dispatcher.BeginInvoke(new Action(OpenSettings));
        }
        catch (ObjectDisposedException)
        {
            AppLogger.Warn("程序正在退出，忽略外部激活请求");
        }
    }

    /// <summary>
    /// 按配置校验并修复开机自启动注册表项。
    /// </summary>
    private void EnsureStartupRegistration()
    {
        if (!_settingsStore.Current.AutoStartEnabled)
        {
            return;
        }

        if (!StartupRegistrar.EnsureRegistered(true, out var error))
        {
            _startupRegistrationError = error;
            AppLogger.Warn($"开机自启动注册失败：{error}");
        }
    }

    /// <summary>
    /// 启动后显示一次状态气泡，优先提示配置或自启动异常。
    /// </summary>
    private void ShowStartupTip()
    {
        if (!string.IsNullOrEmpty(_settingsStore.LastLoadWarning))
        {
            _notifyIcon.ShowBalloonTip(
                8000,
                "健康呵护闹钟",
                _settingsStore.LastLoadWarning!,
                ToolTipIcon.Warning);
            return;
        }

        var hasError = _startupRegistrationError is not null;
        var message = hasError
            ? $"已启动，但开机自启动注册失败：{_startupRegistrationError}"
            : $"已启动，每 {_settingsStore.Current.IntervalMinutes} 分钟提醒你活动一下。";
        _notifyIcon.ShowBalloonTip(
            6000,
            "健康呵护闹钟",
            message,
            hasError ? ToolTipIcon.Warning : ToolTipIcon.Info);
    }

    /// <summary>
    /// 关闭窗口、释放资源并退出消息循环。
    /// </summary>
    private void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _statusTimer.Stop();

        if (_reminderForm is { IsDisposed: false })
        {
            _reminderForm.Close();
        }

        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.Close();
        }

        _scheduler.ReminderDue -= OnReminderDue;
        _scheduler.Dispose();

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _dispatcher.Dispose();
        _appIcon.Dispose();

        AppLogger.Info("健康呵护闹钟已退出");
        ExitThread();
    }
}
