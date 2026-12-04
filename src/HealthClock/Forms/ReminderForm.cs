using System.Drawing.Drawing2D;
using System.Media;
using HealthClock.Models;
using HealthClock.Services;

namespace HealthClock.Forms;

/// <summary>
/// 到点提醒卡片与休息倒计时窗口，两种状态在同一个无边框窗口内切换。
/// </summary>
public sealed class ReminderForm : Form
{
    private const int CardWidth = 420;
    private const int CardHeight = 300;
    private const int MarginSize = 24;
    private const int CornerRadius = 12;

    private readonly AppSettings _settings;
    private readonly IReadOnlyList<ActivityItem> _activities;
    private readonly bool _startInRestMode;
    private readonly System.Windows.Forms.Timer _countdownTimer;
    private readonly Panel _reminderPanel;
    private readonly Panel _restPanel;
    private readonly Label _restCountdownLabel;
    private readonly ProgressBar _restProgressBar;
    private readonly Button _restCompleteButton;

    private int _restTotalSeconds;
    private int _restRemainingSeconds;
    private bool _resting;
    private bool _resultRaised;

    /// <summary>
    /// 用户点击开始休息时触发。
    /// </summary>
    public event EventHandler? RestStarted;

    /// <summary>
    /// 休息倒计时结束或用户提前结束时触发。
    /// </summary>
    public event EventHandler? RestCompleted;

    /// <summary>
    /// 用户选择推迟提醒时触发。
    /// </summary>
    public event EventHandler? Postponed;

    /// <summary>
    /// 用户跳过提醒或直接关闭窗口时触发。
    /// </summary>
    public event EventHandler? Skipped;

    /// <summary>
    /// 创建提醒窗口。
    /// </summary>
    /// <param name="settings">当前配置，用于文案与提示音。</param>
    /// <param name="startRestImmediately">为真时窗口打开后直接进入休息倒计时。</param>
    public ReminderForm(AppSettings settings, bool startRestImmediately)
    {
        _settings = settings;
        _startInRestMode = startRestImmediately;
        _activities = ActivitySelector.Pick(settings.GetEnabledActivities(), 2);
        _restTotalSeconds = Math.Max(1, settings.RestMinutes) * 60;
        _restRemainingSeconds = _restTotalSeconds;

        _countdownTimer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        _countdownTimer.Tick += OnCountdownTick;

        _reminderPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background
        };
        _restPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Visible = false
        };
        _restCountdownLabel = new Label
        {
            Font = Theme.CountdownFont,
            ForeColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = FormatCountdown(_restRemainingSeconds)
        };
        _restProgressBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = _restTotalSeconds,
            Value = _restTotalSeconds,
            Style = ProgressBarStyle.Continuous
        };
        _restCompleteButton = CreateButton(
            "提前结束休息",
            new Size(CardWidth - MarginSize * 2, 42),
            false,
            OnRestCompleteClick);

        BuildLayout();
    }

    /// <summary>
    /// 窗口显示时不抢占当前输入焦点，避免打断正在进行的输入。
    /// </summary>
    protected override bool ShowWithoutActivation => true;

    /// <summary>
    /// 组装窗口与两种状态下的控件布局。
    /// </summary>
    private void BuildLayout()
    {
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Theme.Border;
        Padding = new Padding(1);
        ClientSize = new Size(CardWidth, CardHeight);
        Font = Theme.BodyFont;
        DoubleBuffered = true;

        BuildReminderPanel();
        BuildRestPanel();

        Controls.Add(_restPanel);
        Controls.Add(_reminderPanel);

        ResumeLayout(false);
    }

    /// <summary>
    /// 构建提醒状态下的标题、活动建议与操作按钮。
    /// </summary>
    private void BuildReminderPanel()
    {
        var accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = Theme.Accent
        };

        var titleLabel = new Label
        {
            Text = "该起来活动一下了",
            Bounds = new Rectangle(MarginSize, 22, 330, 32),
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary
        };

        var subtitleLabel = new Label
        {
            Text = $"你已专注 {_settings.IntervalMinutes} 分钟，休息 {_settings.RestMinutes} 分钟吧。",
            Bounds = new Rectangle(MarginSize, 58, 360, 22),
            Font = Theme.SmallFont,
            ForeColor = Theme.TextSecondary
        };

        var activityLabel = new Label
        {
            Text = BuildActivityText(),
            Bounds = new Rectangle(MarginSize, 92, CardWidth - MarginSize * 2, 118),
            Font = Theme.BodyFont,
            ForeColor = Theme.TextPrimary
        };

        var startButton = CreateButton(
            "开始休息",
            new Size(130, 42),
            true,
            OnStartRestClick);
        var postponeButton = CreateButton(
            $"推迟 {_settings.PostponeMinutes} 分钟",
            new Size(120, 42),
            false,
            OnPostponeClick);
        var skipButton = CreateButton(
            "跳过",
            new Size(64, 42),
            false,
            OnSkipClick);

        var buttonBar = new FlowLayoutPanel
        {
            Bounds = new Rectangle(MarginSize, 238, CardWidth - MarginSize * 2, 42),
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Background
        };
        buttonBar.Controls.Add(skipButton);
        buttonBar.Controls.Add(postponeButton);
        buttonBar.Controls.Add(startButton);

        var closeButton = new Button
        {
            Text = "×",
            Bounds = new Rectangle(CardWidth - 42, 8, 30, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Background,
            ForeColor = Theme.TextSecondary,
            Font = new Font(Theme.FontFamilyName, 13F),
            TabStop = false
        };
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.FlatAppearance.MouseOverBackColor = Theme.Surface;
        closeButton.Click += (_, _) => SkipAndClose();

        _reminderPanel.Controls.Add(accentBar);
        _reminderPanel.Controls.Add(titleLabel);
        _reminderPanel.Controls.Add(subtitleLabel);
        _reminderPanel.Controls.Add(activityLabel);
        _reminderPanel.Controls.Add(buttonBar);
        _reminderPanel.Controls.Add(closeButton);
    }

    /// <summary>
    /// 构建休息状态下的倒计时、进度与结束按钮。
    /// </summary>
    private void BuildRestPanel()
    {
        var accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = Theme.Accent
        };

        var titleLabel = new Label
        {
            Text = "休息一下",
            Bounds = new Rectangle(MarginSize, 22, 330, 32),
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary
        };

        var subtitleLabel = new Label
        {
            Text = "离开屏幕，活动身体，远眺放松眼睛。",
            Bounds = new Rectangle(MarginSize, 58, 360, 22),
            Font = Theme.SmallFont,
            ForeColor = Theme.TextSecondary
        };

        _restCountdownLabel.Bounds = new Rectangle(MarginSize, 80, CardWidth - MarginSize * 2, 64);
        _restProgressBar.Bounds = new Rectangle(MarginSize, 150, CardWidth - MarginSize * 2, 10);

        var activityLabel = new Label
        {
            Text = BuildActivityText(),
            Bounds = new Rectangle(MarginSize, 168, CardWidth - MarginSize * 2, 58),
            Font = Theme.SmallFont,
            ForeColor = Theme.TextSecondary
        };

        _restCompleteButton.Bounds = new Rectangle(MarginSize, 238, CardWidth - MarginSize * 2, 42);

        _restPanel.Controls.Add(accentBar);
        _restPanel.Controls.Add(titleLabel);
        _restPanel.Controls.Add(subtitleLabel);
        _restPanel.Controls.Add(_restCountdownLabel);
        _restPanel.Controls.Add(_restProgressBar);
        _restPanel.Controls.Add(activityLabel);
        _restPanel.Controls.Add(_restCompleteButton);
    }

    /// <summary>
    /// 创建统一风格的按钮。
    /// </summary>
    /// <param name="text">按钮文字。</param>
    /// <param name="size">按钮尺寸。</param>
    /// <param name="primary">是否为主按钮。</param>
    /// <param name="onClick">点击事件处理。</param>
    /// <returns>配置完成的按钮实例。</returns>
    private static Button CreateButton(string text, Size size, bool primary, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Size = size,
            FlatStyle = FlatStyle.Flat,
            Font = primary ? Theme.PrimaryButtonFont : Theme.BodyFont,
            BackColor = primary ? Theme.Accent : Theme.Surface,
            ForeColor = primary ? Color.White : Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Margin = new Padding(8, 0, 0, 0),
            TabStop = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = primary ? Theme.AccentDark : Theme.Border;
        button.Click += onClick;
        return button;
    }

    /// <summary>
    /// 生成活动建议文本，清单为空时给出通用建议。
    /// </summary>
    /// <returns>适合在提醒卡片中展示的多行文本。</returns>
    private string BuildActivityText()
    {
        if (_activities.Count == 0)
        {
            return "起身走动两分钟，远眺远处二十秒，再喝一口水。";
        }

        return string.Join(Environment.NewLine, _activities.Select(activity => $"• {activity.Name}：{activity.Description}"));
    }

    /// <summary>
    /// 窗口首次显示时完成定位、圆角与提示音播放。
    /// </summary>
    /// <param name="e">事件参数。</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        PositionOnScreen();
        ApplyRoundedRegion();

        if (_settings.SoundEnabled)
        {
            SystemSounds.Exclamation.Play();
        }

        if (_startInRestMode)
        {
            BeginRest();
        }

        AppLogger.Info(_startInRestMode ? "已开始手动休息" : "已弹出提醒卡片");
    }

    /// <summary>
    /// 窗口尺寸变化时重新应用圆角区域。
    /// </summary>
    /// <param name="e">事件参数。</param>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplyRoundedRegion();
    }

    /// <summary>
    /// 将窗口放置在鼠标所在屏幕工作区的右下角。
    /// </summary>
    private void PositionOnScreen()
    {
        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        var x = area.Right - Width - 16;
        var y = area.Bottom - Height - 16;
        Location = new Point(Math.Max(area.Left, x), Math.Max(area.Top, y));
    }

    /// <summary>
    /// 按当前客户区尺寸设置圆角窗口区域。
    /// </summary>
    private void ApplyRoundedRegion()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        using var path = CreateRoundedRectangle(
            new Rectangle(0, 0, ClientSize.Width, ClientSize.Height),
            CornerRadius);
        var region = new Region(path);
        var previousRegion = Region;
        Region = region;
        previousRegion?.Dispose();
    }

    /// <summary>
    /// 构建圆角矩形路径。
    /// </summary>
    /// <param name="bounds">矩形范围。</param>
    /// <param name="radius">圆角半径。</param>
    /// <returns>可用于填充或裁剪的路径。</returns>
    private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// 进入休息状态并启动倒计时。
    /// </summary>
    private void BeginRest()
    {
        if (_resting)
        {
            return;
        }

        _resting = true;
        _restRemainingSeconds = _restTotalSeconds;
        _reminderPanel.Visible = false;
        _restPanel.Visible = true;
        _restProgressBar.Maximum = _restTotalSeconds;
        UpdateRestCountdown();
        RestStarted?.Invoke(this, EventArgs.Empty);
        _countdownTimer.Start();
        AppLogger.Info($"开始休息，时长 {_settings.RestMinutes} 分钟");
    }

    /// <summary>
    /// 每秒刷新休息倒计时，归零后自动结束休息。
    /// </summary>
    /// <param name="sender">计时器实例。</param>
    /// <param name="e">事件参数。</param>
    private void OnCountdownTick(object? sender, EventArgs e)
    {
        if (_restRemainingSeconds > 0)
        {
            _restRemainingSeconds--;
        }

        UpdateRestCountdown();

        if (_restRemainingSeconds <= 0)
        {
            CompleteRest();
        }
    }

    /// <summary>
    /// 将剩余秒数同步到倒计时标签与进度条。
    /// </summary>
    private void UpdateRestCountdown()
    {
        _restCountdownLabel.Text = FormatCountdown(_restRemainingSeconds);
        _restProgressBar.Value = Math.Clamp(_restRemainingSeconds, _restProgressBar.Minimum, _restProgressBar.Maximum);
    }

    /// <summary>
    /// 把秒数格式化为 mm:ss。
    /// </summary>
    /// <param name="totalSeconds">剩余秒数。</param>
    /// <returns>格式化后的倒计时文本。</returns>
    private static string FormatCountdown(int totalSeconds)
    {
        var minutes = totalSeconds / 60;
        var seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }

    /// <summary>
    /// 主按钮点击处理，开始休息。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnStartRestClick(object? sender, EventArgs e)
    {
        BeginRest();
    }

    /// <summary>
    /// 推迟按钮点击处理。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnPostponeClick(object? sender, EventArgs e)
    {
        RaiseResult(Postponed);
        Close();
    }

    /// <summary>
    /// 跳过按钮点击处理。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnSkipClick(object? sender, EventArgs e)
    {
        SkipAndClose();
    }

    /// <summary>
    /// 休息结束按钮点击处理。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnRestCompleteClick(object? sender, EventArgs e)
    {
        CompleteRest();
    }

    /// <summary>
    /// 结束休息并关闭窗口。
    /// </summary>
    private void CompleteRest()
    {
        if (!_resting)
        {
            return;
        }

        _resting = false;
        _countdownTimer.Stop();
        RaiseResult(RestCompleted);
        Close();
    }

    /// <summary>
    /// 记录跳过结果并关闭窗口。
    /// </summary>
    private void SkipAndClose()
    {
        RaiseResult(Skipped);
        Close();
    }

    /// <summary>
    /// 保证同一种处理结果只上报一次。
    /// </summary>
    /// <param name="handler">需要触发的事件。</param>
    private void RaiseResult(EventHandler? handler)
    {
        if (_resultRaised)
        {
            return;
        }

        _resultRaised = true;
        handler?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 窗口关闭时补全未上报的处理结果，避免调度器一直等待。
    /// </summary>
    /// <param name="e">关闭事件参数。</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _countdownTimer.Stop();

        if (!_resultRaised)
        {
            if (_resting)
            {
                _resting = false;
                RaiseResult(RestCompleted);
            }
            else
            {
                RaiseResult(Skipped);
            }
        }

        base.OnFormClosing(e);
    }

    /// <summary>
    /// 释放计时器资源。
    /// </summary>
    /// <param name="disposing">是否由托管代码主动释放。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _countdownTimer.Tick -= OnCountdownTick;
            _countdownTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
