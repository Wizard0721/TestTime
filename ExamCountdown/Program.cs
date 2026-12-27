using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace ExamCountdown;

public sealed class CountdownApp : Application
{
    public AppData Data { get; set; } = new();
    public DataStore Store { get; }
    public FloatingWindow Float { get; private set; } = null!;
    public bool AlignTopRightOnStartup { get; init; }
    private Forms.NotifyIcon? tray;
    private SettingsWindow? settings;
    private DispatcherTimer? timer;
    private bool exiting;
    private DateOnly lastDate;
    private readonly EventWaitHandle showSignal;

    public CountdownApp(EventWaitHandle signal, string? dataDirectory = null)
    {
        showSignal = signal;
        Store = new DataStore(dataDirectory);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            Data = Store.Load(out var notice);
            // The registry is the source of truth if Windows settings removed the startup entry.
            Data.Preferences.StartWithWindows = StartupEntry.IsEnabled();
            Float = new FloatingWindow(this);
            MainWindow = Float;
            CreateTray();
            Float.Show();
            if (AlignTopRightOnStartup) { Float.MoveToTopRight(); Save(); }
            lastDate = DateOnly.FromDateTime(DateTime.Today);
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            int seconds = 0;
            timer.Tick += (_, _) =>
            {
                if (showSignal.WaitOne(0)) ShowFloat();
                if (++seconds >= 30)
                {
                    seconds = 0;
                    var today = DateOnly.FromDateTime(DateTime.Today);
                    if (today != lastDate) { lastDate = today; Float.Refresh(); }
                    CheckReminders();
                }
            };
            timer.Start();
            if (notice is not null) MessageBox.Show(notice, "考试数据恢复", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("软件启动失败：\n" + ex.Message, "考试倒计时", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void CreateTray()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("显示倒计时", null, (_, _) => Dispatcher.Invoke(ShowFloat));
        menu.Items.Add("移到右上角", null, (_, _) => Dispatcher.Invoke(() =>
        {
            ShowFloat(); Float.MoveToTopRight(); Save();
        }));
        menu.Items.Add("考试与设置", null, (_, _) => Dispatcher.Invoke(OpenSettings));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出软件", null, (_, _) => Dispatcher.Invoke(ExitApp));
        using var executableIcon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        tray = new Forms.NotifyIcon
        {
            Icon = executableIcon is null ? (System.Drawing.Icon)System.Drawing.SystemIcons.Information.Clone() : (System.Drawing.Icon)executableIcon.Clone(),
            Text = "考试倒计时 · 双击显示", ContextMenuStrip = menu, Visible = true
        };
        tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowFloat);
        tray.BalloonTipClicked += (_, _) => Dispatcher.Invoke(ShowFloat);
    }

    public void ShowFloat()
    {
        Float.Show();
        Float.WindowState = WindowState.Normal;
        Float.Refresh();
        Float.LowerToDesktop();
    }

    public void HideFloat()
    {
        if (!Save()) return;
        Float.Hide();
    }

    public void OpenSettings()
    {
        if (settings is not null) { settings.Activate(); return; }
        // The editor is an ordinary application window. Owning it with the desktop
        // tool window would make Windows exempt the editor from Show Desktop too.
        settings = new SettingsWindow(this) { Topmost = false };
        settings.Closed += (_, _) => settings = null;
        settings.Show();
    }

    public void Refresh() { Float.ApplyPreferences(); Float.Refresh(); }

    public bool Save()
    {
        try { Store.Save(Data); return true; }
        catch (Exception ex)
        {
            MessageBox.Show("设置未能保存，请检查数据目录的访问权限和磁盘空间。\n" + Store.FilePath + "\n" + ex.Message,
                "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void CheckReminders()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var due = Countdown.Due(Data, today);
        if (due.Count == 0 || tray is null) return;
        string body = string.Join("\n", due.ConvertAll(e => $"{e.Name} · {Countdown.Label(e, today)}"));
        if (body.Length > 240) body = body[..220] + $"\n共 {due.Count} 门，点击查看";
        tray.ShowBalloonTip(10000, "考试提醒", body, Forms.ToolTipIcon.Info);
        foreach (var exam in due) Data.ReminderLedger.Add(Countdown.ReminderKey(exam, today));
        // The ledger is local-date scoped. Keep recent entries while limiting long-term growth.
        Data.ReminderLedger.RemoveWhere(key => string.CompareOrdinal(key.Split('|')[0], today.AddDays(-40).ToString("yyyy-MM-dd")) < 0);
        Save();
    }

    public void ExitApp()
    {
        if (exiting) return;
        Float.RememberPosition();
        if (!Save()) return;
        exiting = true;
        timer?.Stop();
        tray?.Dispose();
        Shutdown();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        Float?.RememberPosition();
        try { Store.Save(Data); } catch { /* OS shutdown must continue; previous atomic save remains valid. */ }
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        tray?.Dispose();
        base.OnExit(e);
    }
}

public static class StartupEntry
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "ExamCountdown";
    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        return key?.GetValue(Name) is string;
    }
    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        if (!enabled) { key.DeleteValue(Name, false); return; }
        string executable = Environment.ProcessPath!;
        string command = "\"" + executable + "\"";
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            command += " \"" + Path.Combine(AppContext.BaseDirectory, "ExamCountdown.dll") + "\"";
        key.SetValue(Name, command);
    }
}

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--verify") return Verification.Run(args[1]);
        if (args.Length == 2 && args[0] == "--smoke") return Verification.Smoke(args[1]);
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\ExamCountdown.Show");
        using var mutex = new Mutex(true, "Local\\ExamCountdown.SingleInstance", out bool first);
        if (!first) { signal.Set(); return 0; }
        try { return new CountdownApp(signal) { AlignTopRightOnStartup = Array.IndexOf(args, "--align-top-right") >= 0 }.Run(); }
        finally { mutex.ReleaseMutex(); }
    }
}
