using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace ExamCountdown;

public sealed class ExamDraft : INotifyPropertyChanged
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Period { get; set; } = "";
    private string dateText = DateTime.Today.ToString("yyyy-MM-dd");
    public string DateText
    {
        get => dateText;
        set { dateText = value; Changed(); Changed(nameof(Status)); }
    }
    public string Status => !DateOnly.TryParseExact(DateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
        ? "日期待修正" : date < DateOnly.FromDateTime(DateTime.Today) ? "历史" : date == DateOnly.FromDateTime(DateTime.Today) ? "今天" : "待考";
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

public sealed class SettingsWindow : Window
{
    private readonly CountdownApp app;
    private readonly ObservableCollection<ExamDraft> drafts;
    private readonly DataGrid grid;
    private readonly ComboBox display;
    private readonly ComboBox selected;
    private readonly ComboBox reminders;
    private readonly CheckBox startup;
    private readonly Slider opacity;
    private readonly TextBlock error;

    public SettingsWindow(CountdownApp app)
    {
        this.app = app;
        Title = "考试与设置 · 考试倒计时";
        Width = 790; Height = 740; MinWidth = 680; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Brush("#F3F5F8"); Foreground = Theme.Brush("#233047");
        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"); FontSize = 13;
        var root = new Grid { Margin = new Thickness(25, 20, 25, 20), Background = Background };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var title = Theme.TextBlock("考试与设置", 23, Foreground, FontWeights.SemiBold);
        title.Margin = new Thickness(0, 0, 0, 16); root.Children.Add(title);

        var tabs = new TabControl { Background = Brushes.White, BorderBrush = Theme.Brush("#DCE2EA") };
        Grid.SetRow(tabs, 1); root.Children.Add(tabs);
        drafts = new ObservableCollection<ExamDraft>(app.Data.Exams.OrderBy(e => e.Date).Select(e => new ExamDraft
        { Id = e.Id, Name = e.Name, DateText = e.Date.ToString("yyyy-MM-dd"), Period = e.Period }));
        var examsPanel = new Grid { Margin = new Thickness(16) };
        examsPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        examsPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        examsPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        examsPanel.Children.Add(Label("双击单元格修改。日期格式：2027-01-04。历史考试保留在表中。", true));
        grid = new DataGrid
        {
            ItemsSource = drafts, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false,
            CanUserReorderColumns = false, SelectionMode = DataGridSelectionMode.Extended,
            HeadersVisibility = DataGridHeadersVisibility.Column, RowHeight = 36,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HorizontalGridLinesBrush = Theme.Brush("#E8ECF1"), Background = Brushes.White,
            BorderBrush = Theme.Brush("#DCE2EA"), AlternatingRowBackground = Theme.Brush("#F7F9FC"),
            Margin = new Thickness(0, 12, 0, 12), VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        grid.Columns.Add(Column("考试名称", nameof(ExamDraft.Name), 1.4, 150));
        grid.Columns.Add(Column("考试日期", nameof(ExamDraft.DateText), 1.15, 130));
        grid.Columns.Add(Column("节次 / 备注", nameof(ExamDraft.Period), 1.15, 130));
        grid.Columns.Add(new DataGridTextColumn { Header = "状态", Binding = new Binding(nameof(ExamDraft.Status)), IsReadOnly = true, Width = 80 });
        Grid.SetRow(grid, 1); examsPanel.Children.Add(grid);
        var editButtons = new StackPanel { Orientation = Orientation.Horizontal };
        editButtons.Children.Add(Theme.Button("＋ 添加考试", (_, _) =>
        {
            CommitEdits();
            var draft = new ExamDraft { Name = "新考试", Period = "节次待定" };
            drafts.Add(draft); grid.SelectedItem = draft; grid.ScrollIntoView(draft);
        }));
        var delete = Theme.Button("删除选中", (_, _) =>
        {
            CommitEdits();
            foreach (var item in grid.SelectedItems.Cast<ExamDraft>().ToList()) drafts.Remove(item);
        });
        delete.Margin = new Thickness(8, 0, 0, 0); editButtons.Children.Add(delete);
        Grid.SetRow(editButtons, 2); examsPanel.Children.Add(editButtons);
        tabs.Items.Add(new TabItem { Header = "  考试表  ", Content = examsPanel });

        var preferences = app.Data.Preferences;
        var options = new StackPanel { Margin = new Thickness(20) };
        options.Children.Add(Label("浮窗显示"));
        display = Combo(new[] { "最近一门为主，右侧列出后续考试", "列出全部待考考试", "只显示选定的一门考试" });
        display.SelectedIndex = preferences.DisplayMode switch { "all" => 1, "selected" => 2, _ => 0 };
        options.Children.Add(display);
        Theme.Gap(options);
        options.Children.Add(Label("关注的考试（仅在第三种显示方式下生效）"));
        selected = new ComboBox { ItemsSource = drafts, DisplayMemberPath = nameof(ExamDraft.Name), SelectedValuePath = nameof(ExamDraft.Id), MinHeight = 32, Margin = new Thickness(0, 6, 0, 0) };
        selected.SelectedValue = preferences.SelectedExamId;
        if (selected.SelectedIndex < 0 && drafts.Count > 0) selected.SelectedIndex = 0;
        options.Children.Add(selected);
        Theme.Gap(options, 18);
        options.Children.Add(Label("主动提醒"));
        reminders = Combo(new[] { "关闭，只显示浮窗倒计时", "考前 7 天、3 天、1 天及考试当天", "每天首次运行时汇总待考考试" });
        reminders.SelectedIndex = preferences.ReminderMode switch { "milestones" => 1, "daily" => 2, _ => 0 };
        options.Children.Add(reminders);
        var reminderNote = Label("主动提醒只在软件运行期间检查；跨天后也会检查。默认关闭。", true);
        reminderNote.Margin = new Thickness(0, 6, 0, 0); options.Children.Add(reminderNote);
        Theme.Gap(options, 18);
        startup = new CheckBox { Content = "登录 Windows 后自动启动", IsChecked = preferences.StartWithWindows };
        options.Children.Add(Label("浮窗显示在桌面上方、普通软件窗口后方，点击时保持当前软件的焦点。", true));
        Theme.Gap(options, 12); options.Children.Add(startup);
        Theme.Gap(options, 18);
        options.Children.Add(Label("浮窗不透明度（向右更清晰）"));
        opacity = new Slider { Minimum = 0.65, Maximum = 1, Value = preferences.Opacity, TickFrequency = 0.05, IsSnapToTickEnabled = true, Margin = new Thickness(0, 10, 0, 0) };
        options.Children.Add(opacity);
        tabs.Items.Add(new TabItem { Header = "  显示与提醒  ", Content = new ScrollViewer { Content = options, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });

        var info = new StackPanel { Margin = new Thickness(20) };
        info.Children.Add(Label("怎样使用浮窗", false, 18));
        Theme.Gap(info);
        info.Children.Add(Label("拖动浮窗顶部可以移动位置。左侧圆角方块显示最近考试，右侧列出后续科目。\n\n浮窗位于桌面上方、普通软件窗口后方，点击不会抢走当前软件的焦点。\n\n齿轮按钮打开考试与设置。右侧科目悬停可以查看考试日期和节次。\n\n点击最小化图标收进系统托盘；双击托盘图标恢复。\n\n彻底退出：右键托盘图标，选择“退出软件”。\n\n天数按本机日历日期计算，考试当天显示“今天”。次日自动归入历史。", true));
        Theme.Gap(info, 22);
        info.Children.Add(Label("数据保存在本机", false, 18));
        Theme.Gap(info);
        var path = new TextBox { Text = app.Store.FilePath, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(8), BorderBrush = Theme.Brush("#DCE2EA") };
        info.Children.Add(path);
        Theme.Gap(info);
        info.Children.Add(Label("exams.json 是当前配置；exams.json.bak 是上一次保存的备份。\n原始考试表来自你提供的考试时间日程表，未补写具体考试时间。\n便携 EXE 移动位置后，如已开启开机启动，请在设置中重新保存。", true));
        tabs.Items.Add(new TabItem { Header = "  使用说明  ", Content = new ScrollViewer { Content = info, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });

        var bottom = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        bottom.ColumnDefinitions.Add(new ColumnDefinition());
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        error = Theme.TextBlock("修改后点击“保存并应用”生效。", 12, Theme.Brush("#65738A"));
        error.Margin = new Thickness(0, 0, 12, 0); bottom.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(Theme.Button("取消", (_, _) => Close()));
        var save = Theme.Button("保存并应用", (_, _) => SaveChanges(), true);
        save.Margin = new Thickness(8, 0, 0, 0); buttons.Children.Add(save);
        Grid.SetColumn(buttons, 1); bottom.Children.Add(buttons); Grid.SetRow(bottom, 2); root.Children.Add(bottom);
        Content = root;
    }

    private static TextBlock Label(string text, bool muted = false, double size = 13) => Theme.TextBlock(text, size,
        Theme.Brush(muted ? "#65738A" : "#233047"));

    private static DataGridTextColumn Column(string title, string property, double width, double minWidth) => new()
    {
        Header = title, Binding = new Binding(property) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged },
        Width = new DataGridLength(width, DataGridLengthUnitType.Star), MinWidth = minWidth
    };

    private static ComboBox Combo(string[] choices) => new()
    { ItemsSource = choices, MinHeight = 32, Margin = new Thickness(0, 6, 0, 0), SelectedIndex = 0 };

    private void CommitEdits()
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void Fail(string message)
    {
        error.Text = message; error.Foreground = Theme.Brush("#A52C35");
    }

    private void SaveChanges()
    {
        CommitEdits();
        var exams = new System.Collections.Generic.List<Exam>();
        for (int i = 0; i < drafts.Count; i++)
        {
            var row = drafts[i];
            if (string.IsNullOrWhiteSpace(row.Name) || row.Name.Trim().Length > 60)
            { Fail($"第 {i + 1} 行：考试名称需要填写，最长 60 字。"); return; }
            if (!DateOnly.TryParseExact(row.DateText?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.Year < 1900)
            { Fail($"第 {i + 1} 行：请填写有效日期，例如 2027-01-04。"); return; }
            if ((row.Period?.Length ?? 0) > 60) { Fail($"第 {i + 1} 行：节次或备注最长 60 字。"); return; }
            exams.Add(new Exam { Id = row.Id, Name = row.Name.Trim(), Date = date, Period = row.Period?.Trim() ?? "" });
        }
        if (display.SelectedIndex == 2 && selected.SelectedItem is not ExamDraft)
        { Fail("请先选择需要关注的考试。"); return; }

        var old = app.Data.Preferences;
        var preferences = new Preferences
        {
            Topmost = false, StartWithWindows = startup.IsChecked == true,
            Opacity = opacity.Value, Left = old.Left, Top = old.Top,
            DisplayMode = display.SelectedIndex switch { 1 => "all", 2 => "selected", _ => "nearest" },
            SelectedExamId = (selected.SelectedItem as ExamDraft)?.Id,
            ReminderMode = reminders.SelectedIndex switch { 1 => "milestones", 2 => "daily", _ => "off" }
        };
        var candidate = new AppData { Exams = exams, Preferences = preferences, ReminderLedger = new(app.Data.ReminderLedger) };
        bool startupTouched = false;
        try
        {
            DataStore.Validate(candidate);
            if (preferences.StartWithWindows || preferences.StartWithWindows != old.StartWithWindows)
            { StartupEntry.Set(preferences.StartWithWindows); startupTouched = true; }
            app.Store.Save(candidate);
        }
        catch (Exception ex)
        {
            string rollback = "";
            if (startupTouched)
                try { StartupEntry.Set(old.StartWithWindows); }
                catch (Exception rollbackError) { rollback = " 开机启动恢复失败：" + rollbackError.Message; }
            Fail("保存失败：" + ex.Message + rollback); return;
        }
        app.Data = candidate;
        app.Refresh();
        Close();
    }
}
