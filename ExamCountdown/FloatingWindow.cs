using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ExamCountdown;

public sealed class FloatingWindow : Window
{
    public const double FrameWidth = 374;
    public const double FrameHeight = 214;
    public const double ShadowInset = 20;
    public const double DesktopGap = 28;
    private readonly CountdownApp app;
    private readonly Grid body = new();
    private readonly TextBlock todayLabel = Theme.TextBlock("", 10.5, Theme.WidgetMuted);
    private readonly DesktopLayer desktopLayer;

    public FloatingWindow(CountdownApp app)
    {
        this.app = app;
        Title = "考试倒计时";
        Width = FrameWidth + 2 * ShadowInset;
        Height = FrameHeight + 2 * ShadowInset;
        FontFamily = Theme.WidgetFont;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        desktopLayer = new DesktopLayer(this);

        var root = new Grid { Margin = new Thickness(12, 8, 12, 12) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(160) });
        var header = new Grid { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(Theme.TextBlock("考试倒计时", 11.5, Theme.WidgetText, FontWeights.SemiBold));
        todayLabel.HorizontalAlignment = HorizontalAlignment.Right;
        todayLabel.Margin = new Thickness(0, 0, 9, 0);
        Grid.SetColumn(todayLabel, 1); header.Children.Add(todayLabel);
        var controls = new Grid();
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        var settings = Theme.IconButton(Theme.SettingsIcon, "考试与设置", (_, _) => app.OpenSettings());
        var hide = Theme.IconButton(Theme.MinimizeIcon, "收进系统托盘；双击托盘图标恢复", (_, _) => { RememberPosition(); app.HideFloat(); });
        settings.SetValue(Border.CornerRadiusProperty, new CornerRadius(8, 0, 0, 8));
        hide.SetValue(Border.CornerRadiusProperty, new CornerRadius(0, 8, 8, 0));
        controls.Children.Add(settings);
        var divider = new Border { Width = 1, Height = 12, Background = Theme.WidgetLine, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(divider, 1); controls.Children.Add(divider);
        Grid.SetColumn(hide, 2); controls.Children.Add(hide);
        var toolbar = new Border
        {
            Width = 52, Height = 24, Background = Theme.WidgetCard,
            CornerRadius = Theme.WidgetToolbarRadius, Child = controls
        };
        Grid.SetColumn(toolbar, 2); header.Children.Add(toolbar);
        header.MouseLeftButtonDown += (_, e) =>
        {
            for (DependencyObject? current = e.OriginalSource as DependencyObject; current is not null;
                current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
                if (current is Button) return;
            if (e.ButtonState != MouseButtonState.Pressed) return;
            DragMove();
            RememberPosition();
            LowerToDesktop();
            app.Save();
        };
        root.Children.Add(header);
        Grid.SetRow(body, 1); root.Children.Add(body);
        var frame = new Border
        {
            Background = Theme.WidgetSurface, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(1),
            CornerRadius = Theme.WidgetWindowRadius, Child = root
        };
        // Put the effect on a separate silhouette so the live text stays crisp.
        // Transparent outer space keeps the shadow inside our native window bounds.
        var surface = new Grid { Margin = new Thickness(ShadowInset) };
        surface.Children.Add(new Border
        {
            Background = Theme.WidgetSurface, CornerRadius = Theme.WidgetWindowRadius,
            IsHitTestVisible = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = 18, ShadowDepth = 4, Direction = 270,
                Opacity = 0.24, Color = Theme.WidgetShadowColor, RenderingBias = RenderingBias.Quality
            }
        });
        surface.Children.Add(frame);
        Content = surface;

        ApplyPreferences();
        var p = app.Data.Preferences;
        var area = SystemParameters.WorkArea;
        // Existing settings store the visible frame's location, excluding shadow space.
        Left = (p.Left ?? area.Right - FrameWidth - DesktopGap) - ShadowInset;
        Top = (p.Top ?? area.Top + DesktopGap) - ShadowInset;
        Loaded += (_, _) => { ClampToScreen(); LowerToDesktop(); };
        Closing += OnClosing;
        Refresh();
    }

    public void ApplyPreferences()
    {
        // Retained in JSON for compatibility with the first release, always migrated off.
        app.Data.Preferences.Topmost = false;
        Topmost = false;
        Opacity = app.Data.Preferences.Opacity;
        LowerToDesktop();
    }

    public void LowerToDesktop() => desktopLayer.PlaceBehindApplications();

    public void MoveToTopRight()
    {
        var area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - FrameWidth - DesktopGap) - ShadowInset;
        Top = area.Top + DesktopGap - ShadowInset;
        app.Data.Preferences.Left = Left + ShadowInset;
        app.Data.Preferences.Top = Top + ShadowInset;
        LowerToDesktop();
    }

    private void ClampToScreen()
    {
        var source = PresentationSource.FromVisual(this);
        var transform = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        Rect? target = null;
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            var raw = screen.WorkingArea;
            var area = new Rect(transform.Transform(new Point(raw.Left, raw.Top)), transform.Transform(new Point(raw.Right, raw.Bottom)));
            var intersection = Rect.Intersect(new Rect(Left + ShadowInset, Top + ShadowInset, FrameWidth, FrameHeight), area);
            if (!intersection.IsEmpty && intersection.Width >= 80) { target = area; break; }
        }
        var bounds = target ?? SystemParameters.WorkArea;
        Left = Math.Clamp(Left, bounds.Left - ShadowInset, Math.Max(bounds.Left, bounds.Right - FrameWidth) - ShadowInset);
        Top = Math.Clamp(Top, bounds.Top - ShadowInset, Math.Max(bounds.Top, bounds.Bottom - FrameHeight) - ShadowInset);
    }

    public void RememberPosition()
    {
        if (!IsLoaded) return;
        app.Data.Preferences.Left = Left + ShadowInset;
        app.Data.Preferences.Top = Top + ShadowInset;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (Application.Current?.Dispatcher.HasShutdownStarted == true) return;
        e.Cancel = true;
        RememberPosition();
        app.HideFloat();
    }

    public void Refresh(DateOnly? simulatedToday = null)
    {
        var today = simulatedToday ?? DateOnly.FromDateTime(DateTime.Today);
        todayLabel.Text = today.ToString("MM.dd") + " 周" + "日一二三四五六"[(int)today.DayOfWeek];
        body.Children.Clear(); body.ColumnDefinitions.Clear();
        var upcoming = Countdown.Upcoming(app.Data.Exams, today);
        var p = app.Data.Preferences;
        Exam? focus = p.DisplayMode == "selected" ? app.Data.Exams.FirstOrDefault(e => e.Id == p.SelectedExamId) : upcoming.FirstOrDefault();
        if (p.DisplayMode != "all")
        {
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            body.ColumnDefinitions.Add(new ColumnDefinition());
            body.Children.Add(focus is not null ? FocusCard(focus, today, p.DisplayMode == "selected") : EmptyCard(p.DisplayMode == "selected"));
        }
        else body.ColumnDefinitions.Add(new ColumnDefinition());

        if (p.DisplayMode == "selected")
        {
            var note = Theme.Stack(Theme.TextBlock("关注的考试", 11, Theme.WidgetMuted), new Border { Height = 8 },
                Theme.TextBlock("点齿轮可修改考试，\n或切回最近一门。", 11, Theme.WidgetMuted));
            note.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(note, 2); body.Children.Add(note); return;
        }
        var rows = p.DisplayMode == "all" ? upcoming : upcoming.Where(e => e.Id != focus?.Id).ToList();
        var sidebar = new Grid();
        sidebar.RowDefinitions.Add(new RowDefinition { Height = new GridLength(16) });
        sidebar.RowDefinitions.Add(new RowDefinition());
        var heading = new Grid { Margin = new Thickness(3, 0, 3, 0) };
        heading.Children.Add(Theme.TextBlock(p.DisplayMode == "all" ? "待考" : "后续", 10.5, Theme.WidgetMuted));
        var count = Theme.TextBlock($"{rows.Count} 门", 10.5, Theme.WidgetMuted);
        count.HorizontalAlignment = HorizontalAlignment.Right;
        heading.Children.Add(count); sidebar.Children.Add(heading);
        var list = new StackPanel();
        foreach (var exam in rows) list.Children.Add(ExamRow(exam, today));
        if (rows.Count == 0) list.Children.Add(Theme.TextBlock(upcoming.Count == 0 ? "可以添加新的考试。" : "这是最后一门。", 11, Theme.WidgetMuted));
        var scroll = new ScrollViewer
        {
            Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false
        };
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Theme.ScrollbarStyle);
        Grid.SetRow(scroll, 1); sidebar.Children.Add(scroll);
        Grid.SetColumn(sidebar, p.DisplayMode == "all" ? 0 : 2); body.Children.Add(sidebar);
    }

    private static UIElement EmptyCard(bool selected) => new Border
    {
        Width = 160, Height = 160, CornerRadius = Theme.WidgetCardRadius, Background = Theme.WidgetCard,
        Padding = new Thickness(14), Child = Theme.Stack(Theme.TextBlock(selected ? "请选择考试" : "暂无待考", 18, Theme.WidgetText, FontWeights.SemiBold),
            new Border { Height = 10 }, Theme.TextBlock("点击齿轮打开考试表。", 10.5, Theme.WidgetMuted))
    };

    private static UIElement FocusCard(Exam exam, DateOnly today, bool selected)
    {
        int days = Countdown.Days(exam, today);
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(29) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(31) });
        var name = Theme.TextBlock(exam.Name, 20, Theme.WidgetText, FontWeights.Medium);
        name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.TextAlignment = TextAlignment.Center; name.ToolTip = exam.Name; layout.Children.Add(name);
        var number = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -3, 0, 0)
        };
        var color = days < 0 ? Theme.WidgetMuted : days <= 1 ? Theme.Brush("#AD3D3B") : Theme.WidgetText;
        var digits = Theme.TextBlock(days == 0 ? "今天" : Math.Abs(days).ToString(), days == 0 ? 32 : Math.Abs(days) >= 10000 ? 29 : Math.Abs(days) >= 1000 ? 36 : 58,
            color, days == 0 ? FontWeights.Medium : FontWeights.Normal);
        digits.FontFamily = days == 0 ? Theme.WidgetFont : Theme.WidgetNumberFont;
        Typography.SetNumeralAlignment(digits, FontNumeralAlignment.Tabular);
        number.Children.Add(digits);
        if (days != 0)
        {
            var unit = Theme.TextBlock(days < 0 ? "天前" : "天", 10.5, Theme.WidgetMuted);
            unit.VerticalAlignment = VerticalAlignment.Bottom; unit.Margin = new Thickness(4, 0, 0, 14); number.Children.Add(unit);
        }
        Grid.SetRow(number, 1); layout.Children.Add(number);
        var metadata = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        var date = Theme.TextBlock(exam.Date.ToString("MM.dd") + "  周" + "日一二三四五六"[(int)exam.Date.DayOfWeek], 10.5, Theme.WidgetMuted);
        date.TextAlignment = TextAlignment.Center; metadata.Children.Add(date);
        var period = Theme.TextBlock(exam.Period, 10, Theme.WidgetMuted);
        period.TextWrapping = TextWrapping.NoWrap; period.TextTrimming = TextTrimming.CharacterEllipsis;
        period.TextAlignment = TextAlignment.Center;
        period.Margin = new Thickness(0, 2, 0, 0); metadata.Children.Add(period);
        Grid.SetRow(metadata, 2); layout.Children.Add(metadata);
        return new Border
        {
            Width = 160, Height = 160, CornerRadius = Theme.WidgetCardRadius, Padding = new Thickness(12),
            Background = Theme.WidgetCard, Child = layout,
            ToolTip = (selected ? "关注考试" : "最近考试") + "\n" + exam.Name + "\n" + exam.Date.ToString("yyyy-MM-dd") + " " + exam.Period
        };
    }

    private static UIElement ExamRow(Exam exam, DateOnly today)
    {
        var row = new Grid { Height = 18, Margin = new Thickness(3, 0, 3, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(43) });
        var name = Theme.TextBlock(exam.Name, 11.5, Theme.WidgetText);
        name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; row.Children.Add(name);
        int days = Countdown.Days(exam, today);
        var label = Theme.TextBlock(days == 0 ? "今天" : $"{days} 天", 11.5, days <= 1 ? Theme.Brush("#AD3D3B") : Theme.WidgetMuted);
        Typography.SetNumeralAlignment(label, FontNumeralAlignment.Tabular);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(label, 1); row.Children.Add(label);
        var surface = new Border
        {
            Child = row, CornerRadius = new CornerRadius(4), Background = Brushes.Transparent,
            ToolTip = exam.Name + "\n" + exam.Date.ToString("yyyy-MM-dd") + " " + exam.Period
        };
        ToolTipService.SetInitialShowDelay(surface, 350);
        surface.MouseEnter += (_, _) => surface.Background = Theme.WidgetHover;
        surface.MouseLeave += (_, _) => surface.Background = Brushes.Transparent;
        return surface;
    }
}
