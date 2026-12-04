using HealthClock.Models;
using HealthClock.Services;

namespace HealthClock.Forms;

/// <summary>
/// 设置窗口，提供基础参数、工作时间与活动清单的编辑与保存。
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _working;
    private readonly NumericUpDown _intervalInput = new();
    private readonly NumericUpDown _restInput = new();
    private readonly NumericUpDown _postponeInput = new();
    private readonly NumericUpDown _idleThresholdInput = new();
    private readonly CheckBox _soundCheck = new();
    private readonly CheckBox _autoStartCheck = new();
    private readonly CheckBox _skipFullScreenCheck = new();
    private readonly CheckBox _skipIdleCheck = new();
    private readonly CheckBox _workHoursCheck = new();
    private readonly CheckBox _weekdayOnlyCheck = new();
    private readonly DateTimePicker _workStartPicker = new();
    private readonly DateTimePicker _workEndPicker = new();
    private readonly ListView _activityList = new();
    private readonly TextBox _activityNameInput = new();
    private readonly TextBox _activityDescriptionInput = new();
    private readonly Button _updateActivityButton = new();
    private readonly Button _deleteActivityButton = new();

    /// <summary>
    /// 配置成功保存并持久化后触发。
    /// </summary>
    public event EventHandler? Saved;

    /// <summary>
    /// 创建设置窗口。
    /// </summary>
    /// <param name="settings">当前生效的配置，窗口内部使用其副本编辑。</param>
    public SettingsForm(AppSettings settings)
    {
        _working = settings.Clone();
        ConfigureInputs();
        BuildLayout();
        LoadValues();
    }

    /// <summary>
    /// 统一配置数值输入框的范围与宽度。
    /// </summary>
    private void ConfigureInputs()
    {
        ConfigureNumeric(_intervalInput, 5, 480);
        ConfigureNumeric(_restInput, 1, 60);
        ConfigureNumeric(_postponeInput, 1, 120);
        ConfigureNumeric(_idleThresholdInput, 1, 180);

        _soundCheck.Text = "提醒时播放系统提示音";
        _autoStartCheck.Text = "随 Windows 登录自动启动";
        _skipFullScreenCheck.Text = "全屏、演示或会议时自动跳过";
        _skipIdleCheck.Text = "长时间无操作时自动跳过";
        _workHoursCheck.Text = "启用工作时间限制";
        _weekdayOnlyCheck.Text = "仅周一至周五提醒";

        foreach (var checkBox in new[]
                 {
                     _soundCheck, _autoStartCheck, _skipFullScreenCheck,
                     _skipIdleCheck, _workHoursCheck, _weekdayOnlyCheck
                 })
        {
            checkBox.AutoSize = true;
            checkBox.Anchor = AnchorStyles.Left;
            checkBox.ForeColor = Theme.TextPrimary;
        }

        ConfigureTimePicker(_workStartPicker);
        ConfigureTimePicker(_workEndPicker);

        _activityNameInput.Dock = DockStyle.Fill;
        _activityNameInput.Margin = new Padding(0, 8, 0, 8);
        _activityDescriptionInput.Dock = DockStyle.Fill;
        _activityDescriptionInput.Margin = new Padding(0, 8, 0, 8);

        _updateActivityButton.Text = "保存修改";
        ConfigureDialogButton(_updateActivityButton);
        _updateActivityButton.Click += OnUpdateActivityClick;
        _updateActivityButton.Enabled = false;

        _deleteActivityButton.Text = "删除";
        ConfigureDialogButton(_deleteActivityButton);
        _deleteActivityButton.Click += OnDeleteActivityClick;
        _deleteActivityButton.Enabled = false;
    }

    /// <summary>
    /// 配置数值输入框的最小值、最大值与宽度。
    /// </summary>
    /// <param name="input">数值输入框。</param>
    /// <param name="minimum">最小值。</param>
    /// <param name="maximum">最大值。</param>
    private static void ConfigureNumeric(NumericUpDown input, decimal minimum, decimal maximum)
    {
        input.Minimum = minimum;
        input.Maximum = maximum;
        input.Width = 110;
        input.TextAlign = HorizontalAlignment.Left;
        input.Anchor = AnchorStyles.Left;
    }

    /// <summary>
    /// 配置时间选择器为 24 小时制的上下调节模式。
    /// </summary>
    /// <param name="picker">时间选择器。</param>
    private static void ConfigureTimePicker(DateTimePicker picker)
    {
        picker.Format = DateTimePickerFormat.Custom;
        picker.CustomFormat = "HH:mm";
        picker.ShowUpDown = true;
        picker.Width = 110;
        picker.Anchor = AnchorStyles.Left;
    }

    /// <summary>
    /// 配置对话框中的次要按钮样式。
    /// </summary>
    /// <param name="button">待配置按钮。</param>
    private static void ConfigureDialogButton(Button button)
    {
        button.Size = new Size(96, 34);
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Theme.Surface;
        button.ForeColor = Theme.TextPrimary;
        button.Margin = new Padding(8, 0, 0, 0);
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.Border;
    }

    /// <summary>
    /// 组装窗口整体布局与三个设置页签。
    /// </summary>
    private void BuildLayout()
    {
        SuspendLayout();

        Text = "健康呵护闹钟 — 设置";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(680, 580);
        Font = Theme.BodyFont;
        BackColor = Theme.Background;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);

        var tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(16, 6)
        };
        tabControl.TabPages.Add(CreateBasicTab());
        tabControl.TabPages.Add(CreateWorkHoursTab());
        tabControl.TabPages.Add(CreateActivityTab());

        var buttonPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            BackColor = Theme.Background
        };
        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 14, 20, 0)
        };
        var cancelButton = new Button
        {
            Text = "取消"
        };
        ConfigureDialogButton(cancelButton);
        cancelButton.Click += (_, _) => Close();

        var saveButton = new Button
        {
            Text = "保存"
        };
        ConfigureDialogButton(saveButton);
        saveButton.BackColor = Theme.Accent;
        saveButton.ForeColor = Color.White;
        saveButton.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
        saveButton.Click += OnSaveClick;

        buttonFlow.Controls.Add(cancelButton);
        buttonFlow.Controls.Add(saveButton);
        buttonPanel.Controls.Add(buttonFlow);

        Controls.Add(tabControl);
        Controls.Add(buttonPanel);

        ResumeLayout(false);
    }

    /// <summary>
    /// 创建基础设置页签。
    /// </summary>
    /// <returns>包含提醒节奏与自动跳过选项的页签。</returns>
    private TabPage CreateBasicTab()
    {
        var tab = new TabPage("基础设置")
        {
            BackColor = Theme.Background,
            Padding = new Padding(6)
        };
        var panel = CreateSettingsPanel();

        AddRow(panel, "提醒间隔（分钟）", _intervalInput);
        AddRow(panel, "休息时长（分钟）", _restInput);
        AddRow(panel, "推迟时长（分钟）", _postponeInput);
        AddRow(panel, "提示音", _soundCheck);
        AddRow(panel, "开机启动", _autoStartCheck);
        AddRow(panel, "全屏免打扰", _skipFullScreenCheck);
        AddRow(panel, "离开座位免打扰", _skipIdleCheck);
        AddRow(panel, "空闲判定阈值（分钟）", _idleThresholdInput);
        AddNote(panel, "空闲阈值仅在启用「离开座位免打扰」时生效；提醒间隔建议设置在 30 至 90 分钟之间。");

        tab.Controls.Add(panel);
        return tab;
    }

    /// <summary>
    /// 创建工作时间页签。
    /// </summary>
    /// <returns>包含工作时间段与工作日选项的页签。</returns>
    private TabPage CreateWorkHoursTab()
    {
        var tab = new TabPage("工作时间")
        {
            BackColor = Theme.Background,
            Padding = new Padding(6)
        };
        var panel = CreateSettingsPanel();

        AddRow(panel, "工作时间限制", _workHoursCheck);
        AddRow(panel, "开始时间", _workStartPicker);
        AddRow(panel, "结束时间", _workEndPicker);
        AddRow(panel, "工作日限制", _weekdayOnlyCheck);
        AddNote(panel, "开始时间晚于结束时间表示跨午夜，例如 22:00 至 06:00；开始与结束时间相同表示全天提醒。");
        AddNote(panel, "关闭工作时间限制后，提醒将在全天按设定间隔运行；工作日限制可独立生效。");

        tab.Controls.Add(panel);
        return tab;
    }

    /// <summary>
    /// 创建活动清单页签。
    /// </summary>
    /// <returns>支持增删改与启停的活动管理页签。</returns>
    private TabPage CreateActivityTab()
    {
        var tab = new TabPage("活动清单")
        {
            BackColor = Theme.Background,
            Padding = new Padding(10)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

        _activityList.Dock = DockStyle.Fill;
        _activityList.View = View.Details;
        _activityList.CheckBoxes = true;
        _activityList.FullRowSelect = true;
        _activityList.MultiSelect = false;
        _activityList.HideSelection = false;
        _activityList.GridLines = false;
        _activityList.Columns.Add("活动名称", 180);
        _activityList.Columns.Add("说明", 340);
        _activityList.SelectedIndexChanged += OnActivitySelectionChanged;

        layout.Controls.Add(_activityList, 0, 0);
        layout.SetColumnSpan(_activityList, 2);

        layout.Controls.Add(CreateLabel("活动名称"), 0, 1);
        layout.Controls.Add(_activityNameInput, 1, 1);

        layout.Controls.Add(CreateLabel("活动说明"), 0, 2);
        layout.Controls.Add(_activityDescriptionInput, 1, 2);

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };
        var addButton = new Button
        {
            Text = "新增"
        };
        ConfigureDialogButton(addButton);
        addButton.Click += OnAddActivityClick;

        buttonFlow.Controls.Add(addButton);
        buttonFlow.Controls.Add(_updateActivityButton);
        buttonFlow.Controls.Add(_deleteActivityButton);
        layout.Controls.Add(buttonFlow, 0, 3);
        layout.SetColumnSpan(buttonFlow, 2);

        tab.Controls.Add(layout);
        return tab;
    }

    /// <summary>
    /// 创建设置页使用的两列表格容器。
    /// </summary>
    /// <returns>已配置列宽与滚动行为的表格容器。</returns>
    private static TableLayoutPanel CreateSettingsPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoScroll = true,
            Padding = new Padding(16, 10, 16, 10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        return panel;
    }

    /// <summary>
    /// 向表格追加一行带标签的设置项。
    /// </summary>
    /// <param name="panel">目标表格容器。</param>
    /// <param name="labelText">左侧标签文字。</param>
    /// <param name="control">右侧输入控件。</param>
    private static void AddRow(TableLayoutPanel panel, string labelText, Control control)
    {
        var rowIndex = panel.RowCount;
        panel.RowCount = rowIndex + 1;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        panel.Controls.Add(CreateLabel(labelText), 0, rowIndex);
        panel.Controls.Add(control, 1, rowIndex);
    }

    /// <summary>
    /// 向表格追加一条跨两列的说明文字。
    /// </summary>
    /// <param name="panel">目标表格容器。</param>
    /// <param name="text">说明内容。</param>
    private static void AddNote(TableLayoutPanel panel, string text)
    {
        var rowIndex = panel.RowCount;
        panel.RowCount = rowIndex + 1;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        var label = new Label
        {
            Text = text,
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Theme.TextSecondary,
            Font = Theme.SmallFont,
            TextAlign = ContentAlignment.MiddleLeft
        };
        panel.Controls.Add(label, 0, rowIndex);
        panel.SetColumnSpan(label, 2);
    }

    /// <summary>
    /// 创建统一风格的设置项标签。
    /// </summary>
    /// <param name="text">标签文字。</param>
    /// <returns>配置完成的标签控件。</returns>
    private static Label CreateLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.TextPrimary
        };
    }

    /// <summary>
    /// 将配置值填充到各输入控件。
    /// </summary>
    private void LoadValues()
    {
        _intervalInput.Value = _working.IntervalMinutes;
        _restInput.Value = _working.RestMinutes;
        _postponeInput.Value = _working.PostponeMinutes;
        _idleThresholdInput.Value = _working.IdleThresholdMinutes;

        _soundCheck.Checked = _working.SoundEnabled;
        _autoStartCheck.Checked = _working.AutoStartEnabled;
        _skipFullScreenCheck.Checked = _working.SkipWhenFullScreen;
        _skipIdleCheck.Checked = _working.SkipWhenIdle;
        _workHoursCheck.Checked = _working.WorkHoursEnabled;
        _weekdayOnlyCheck.Checked = _working.WeekdayOnly;

        _workStartPicker.Value = DateTime.Today.Add(_working.WorkStartTime.ToTimeSpan());
        _workEndPicker.Value = DateTime.Today.Add(_working.WorkEndTime.ToTimeSpan());

        _activityList.Items.Clear();
        foreach (var activity in _working.Activities)
        {
            var item = new ListViewItem(activity.Name)
            {
                Checked = activity.Enabled
            };
            item.SubItems.Add(activity.Description);
            _activityList.Items.Add(item);
        }
    }

    /// <summary>
    /// 选中活动变化时同步编辑框内容与按钮可用状态。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnActivitySelectionChanged(object? sender, EventArgs e)
    {
        var hasSelection = _activityList.SelectedItems.Count > 0;
        _updateActivityButton.Enabled = hasSelection;
        _deleteActivityButton.Enabled = hasSelection;

        if (!hasSelection)
        {
            return;
        }

        var item = _activityList.SelectedItems[0];
        _activityNameInput.Text = item.Text;
        _activityDescriptionInput.Text = item.SubItems[1].Text;
    }

    /// <summary>
    /// 新增一条活动到清单。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnAddActivityClick(object? sender, EventArgs e)
    {
        var name = _activityNameInput.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "请先填写活动名称。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var item = new ListViewItem(name)
        {
            Checked = true
        };
        item.SubItems.Add(_activityDescriptionInput.Text.Trim());
        _activityList.Items.Add(item);
        _activityList.SelectedItems.Clear();
        item.Selected = true;
        _activityList.EnsureVisible(item.Index);
        _activityNameInput.Clear();
        _activityDescriptionInput.Clear();
    }

    /// <summary>
    /// 将编辑框内容保存到选中的活动。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnUpdateActivityClick(object? sender, EventArgs e)
    {
        if (_activityList.SelectedItems.Count == 0)
        {
            return;
        }

        var name = _activityNameInput.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "活动名称不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var item = _activityList.SelectedItems[0];
        item.Text = name;
        item.SubItems[1].Text = _activityDescriptionInput.Text.Trim();
    }

    /// <summary>
    /// 从清单中删除选中的活动。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnDeleteActivityClick(object? sender, EventArgs e)
    {
        if (_activityList.SelectedItems.Count == 0)
        {
            return;
        }

        _activityList.Items.Remove(_activityList.SelectedItems[0]);
        _activityNameInput.Clear();
        _activityDescriptionInput.Clear();
    }

    /// <summary>
    /// 收集界面输入，同步开机启动项并持久化配置。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    private void OnSaveClick(object? sender, EventArgs e)
    {
        if (_activityList.Items.Count == 0)
        {
            var confirm = MessageBox.Show(
                this,
                "活动清单为空，提醒时将只显示通用建议。仍要保存吗？",
                "确认",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
        }

        _working.IntervalMinutes = (int)_intervalInput.Value;
        _working.RestMinutes = (int)_restInput.Value;
        _working.PostponeMinutes = (int)_postponeInput.Value;
        _working.IdleThresholdMinutes = (int)_idleThresholdInput.Value;
        _working.SoundEnabled = _soundCheck.Checked;
        _working.AutoStartEnabled = _autoStartCheck.Checked;
        _working.SkipWhenFullScreen = _skipFullScreenCheck.Checked;
        _working.SkipWhenIdle = _skipIdleCheck.Checked;
        _working.WorkHoursEnabled = _workHoursCheck.Checked;
        _working.WeekdayOnly = _weekdayOnlyCheck.Checked;
        _working.WorkStartTime = TimeOnly.FromDateTime(_workStartPicker.Value);
        _working.WorkEndTime = TimeOnly.FromDateTime(_workEndPicker.Value);
        _working.Activities = _activityList.Items
            .Cast<ListViewItem>()
            .Select(item => new ActivityItem
            {
                Name = item.Text,
                Description = item.SubItems[1].Text,
                Enabled = item.Checked
            })
            .ToList();

        if (!StartupRegistrar.TrySetEnabled(_working.AutoStartEnabled, out var startupError))
        {
            MessageBox.Show(
                this,
                $"同步开机自启动设置失败：{startupError}",
                "保存失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        try
        {
            SettingsStore.Instance.Replace(_working);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                this,
                $"保存配置失败：{ex.Message}",
                "保存失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        AppLogger.Info("设置已更新");
        Saved?.Invoke(this, EventArgs.Empty);
        DialogResult = DialogResult.OK;
        Close();
    }
}
