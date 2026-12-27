using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExamCountdown;

public static class Verification
{
    public static int Smoke(string reportPath)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(reportPath))!;
        Directory.CreateDirectory(directory);
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset);
        var app = new CountdownApp(signal, Path.Combine(directory, "smoke-data"));
        int result = 1;
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            try
            {
                if (!app.Float.IsLoaded || !app.Float.IsVisible || app.Float.ActualWidth < 300)
                    throw new InvalidOperationException("浮窗未完成实际加载。");
                if (!DesktopLayer.IsNonActivating(app.Float) || app.Float.Topmost)
                    throw new InvalidOperationException("浮窗具有置顶或激活样式。");
                app.OpenSettings();
                var settings = app.Windows.OfType<SettingsWindow>().Single();
                await Task.Delay(250); // Let the independent editor complete its Loaded/render pass.
                settings.UpdateLayout();
                if (!settings.IsLoaded || !settings.IsVisible) throw new InvalidOperationException("管理窗口未加载。");
                settings.Activate();
                await Task.Delay(1000);
                var foreground = DesktopLayer.ForegroundWindow;
                app.ShowFloat();
                if (DesktopLayer.ForegroundWindow != foreground) throw new InvalidOperationException("显示浮窗抢走了焦点。");
                if (!DesktopLayer.IsBehind(app.Float, settings)) throw new InvalidOperationException("浮窗高于普通软件窗口。");
                if (!DesktopLayer.IsAboveDesktop(app.Float)) throw new InvalidOperationException("浮窗低于桌面层。");
                app.Float.MoveToTopRight();
                await Task.Delay(300);
                var workArea = SystemParameters.WorkArea;
                double topGap = app.Float.Top + FloatingWindow.ShadowInset - workArea.Top;
                double rightGap = workArea.Right - app.Float.Left - FloatingWindow.ShadowInset - FloatingWindow.FrameWidth;
                if (Math.Abs(topGap - 28) > 0.5 || Math.Abs(rightGap - 28) > 0.5)
                    throw new InvalidOperationException($"右上角留白不正确：上 {topGap}，右 {rightGap}。");
                app.Float.RememberPosition();
                app.Store.Save(app.Data);
                if (app.Store.Load(out _).Exams.Count != 10) throw new InvalidOperationException("运行时保存失败。");
                var bounds = new Rect(app.Float.Left, app.Float.Top, app.Float.Width, app.Float.Height);
                var shellType = Type.GetTypeFromProgID("Shell.Application")!;
                object shell = Activator.CreateInstance(shellType)!;
                bool desktopShown = false;
                void ToggleDesktop() => shellType.InvokeMember("ToggleDesktop", BindingFlags.InvokeMethod, null, shell, null);
                try
                {
                    for (int cycle = 0; cycle < 2; cycle++)
                    {
                        ToggleDesktop(); desktopShown = true;
                        await Task.Delay(1000);
                        // Explorer may still have a prior Show Desktop toggle recorded
                        // while a newly created editor is visible. Normalize that shell
                        // state, then request a verified transition into desktop view.
                        if (DesktopLayer.IsRendered(settings) && DesktopLayer.IsAboveDesktop(settings))
                        {
                            desktopShown = false;
                            ToggleDesktop(); desktopShown = true;
                            await Task.Delay(1000);
                        }
                        if (DesktopLayer.IsRendered(settings) && DesktopLayer.IsAboveDesktop(settings))
                            throw new InvalidOperationException($"第 {cycle + 1} 轮系统未进入显示桌面状态，无法验证。管理窗口 {settings.WindowState} ({new System.Windows.Interop.WindowInteropHelper(settings).Handle:X})，浮窗 {new System.Windows.Interop.WindowInteropHelper(app.Float).Handle:X}，前台 {DesktopLayer.ForegroundWindow:X}。");
                        if (!DesktopLayer.IsRendered(app.Float) || !DesktopLayer.IsAboveDesktop(app.Float))
                            throw new InvalidOperationException("显示桌面后浮窗被隐藏或被桌面覆盖。");
                        if (!DesktopLayer.IsExposedAtCard(app.Float))
                            throw new InvalidOperationException("显示桌面后浮窗卡片被其他窗口遮挡。" + DesktopLayer.DescribeNativeState(app.Float));
                        if (new Rect(app.Float.Left, app.Float.Top, app.Float.Width, app.Float.Height) != bounds)
                            throw new InvalidOperationException($"显示桌面后浮窗位置或尺寸变化。之前 {bounds.Left:R},{bounds.Top:R},{bounds.Width:R},{bounds.Height:R}；之后 {app.Float.Left:R},{app.Float.Top:R},{app.Float.Width:R},{app.Float.Height:R}。" + DesktopLayer.DescribeNativeState(app.Float));
                        if (!DesktopLayer.IsNonActivating(app.Float))
                            throw new InvalidOperationException("显示桌面后浮窗被置顶或具有激活样式。");
                        ToggleDesktop(); desktopShown = false;
                        await Task.Delay(1500);
                        settings.Activate();
                        await Task.Delay(400);
                        if (!DesktopLayer.IsBehind(app.Float, settings))
                            throw new InvalidOperationException("恢复软件后浮窗高于普通窗口。");
                        var restoredForeground = DesktopLayer.ForegroundWindow;
                        await Task.Delay(600);
                        if (DesktopLayer.ForegroundWindow != restoredForeground)
                            throw new InvalidOperationException($"桌面层维护期间前台变化：{restoredForeground:X} → {DesktopLayer.ForegroundWindow:X}，浮窗 {new System.Windows.Interop.WindowInteropHelper(app.Float).Handle:X}。");
                    }
                    app.HideFloat();
                    await Task.Delay(500);
                    if (DesktopLayer.IsRendered(app.Float)) throw new InvalidOperationException("主动收进托盘后浮窗仍显示。");
                    app.ShowFloat();
                    await Task.Delay(400);
                    if (!DesktopLayer.IsRendered(app.Float) || !DesktopLayer.IsBehind(app.Float, settings))
                        throw new InvalidOperationException("托盘恢复后的浮窗状态错误。");
                }
                finally
                {
                    if (desktopShown) ToggleDesktop();
                    Marshal.FinalReleaseComObject(shell);
                }
                File.WriteAllText(reportPath, JsonSerializer.Serialize(new
                {
                    passed = true, checkedAt = DateTimeOffset.Now,
                    checks = new[] { "WPF 消息循环", "紧凑浮窗实际加载", "管理窗口加载", "关闭置顶和窗口激活", "恢复浮窗不抢焦点", "低于普通软件窗口", "高于桌面图标宿主", "上沿右沿均留白 28", "独立数据目录保存", "两轮系统显示桌面后浮窗保持可见", "桌面状态下原生卡片命中确认未被遮挡", "显示桌面后位置和尺寸不变", "恢复软件后仍在软件后方", "桌面层维护不抢焦点", "主动收进托盘及恢复", "正常退出" }
                }, new JsonSerializerOptions { WriteIndented = true }));
                result = 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(reportPath, JsonSerializer.Serialize(new { passed = false, detail = ex.ToString() }));
            }
            finally { app.ExitApp(); }
        };
        app.Startup += (_, _) => timer.Start();
        app.Run();
        return result;
    }

    public static int Run(string reportPath)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(reportPath))!;
        Directory.CreateDirectory(directory);
        var checks = new List<object>();
        int failures = 0;
        void Check(string name, Action action)
        {
            try { action(); checks.Add(new { name, passed = true, detail = "" }); }
            catch (Exception ex) { failures++; checks.Add(new { name, passed = false, detail = ex.ToString() }); }
        }
        void Assert(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        var today = new DateOnly(2026, 12, 27);
        var data = AppData.CreateDefault();
        Check("图片录入 10 门考试", () => Assert(data.Exams.Count == 10, "课程数量错误"));
        Check("日期对应图片星期", () =>
        {
            var weekdays = new[] { 2, 1, 3, 4, 5, 6, 1, 2, 3, 5 };
            Assert(data.Exams.Select((e, i) => (int)e.Date.DayOfWeek == weekdays[i]).All(v => v), "星期不匹配");
        });
        Check("最近考试与跨年天数", () =>
        {
            var next = Countdown.Upcoming(data.Exams, today).First();
            Assert(next.Name == "商法" && Countdown.Days(next, today) == 8, "最近考试不是 8 天后的商法");
        });
        Check("税法进入历史", () => Assert(Countdown.Upcoming(data.Exams, today).Count == 9 && Countdown.Days(data.Exams[0], today) == -26, "历史处理错误"));
        Check("默认关闭主动提醒", () => Assert(Countdown.Due(data, today).Count == 0 && data.Preferences.ReminderMode == "off", "主动提醒未关闭"));
        Check("默认关闭窗口置顶", () => Assert(!data.Preferences.Topmost, "默认置顶仍开启"));
        Check("考试当天仍保留且显示今天", () =>
        {
            var date = new DateOnly(2027, 1, 4);
            Assert(Countdown.Upcoming(data.Exams, date).First().Name == "商法" && Countdown.Label(data.Exams[1], date) == "今天考试", "当天处理错误");
        });
        Check("考试次日自动换下一门", () => Assert(Countdown.Upcoming(data.Exams, new DateOnly(2027, 1, 5)).First().Name == "营销原理", "未切换下一门"));
        Check("全部结束为空列表", () => Assert(Countdown.Upcoming(data.Exams, new DateOnly(2027, 1, 16)).Count == 0, "结束状态错误"));
        Check("闰年日历差", () => Assert(Countdown.Days(new Exam { Date = new DateOnly(2028, 3, 1) }, new DateOnly(2028, 2, 28)) == 2, "闰年计算错误"));
        Check("同日多门考试保留", () => Assert(Countdown.Upcoming(new[] { new Exam { Name = "A", Date = today }, new Exam { Name = "B", Date = today } }, today).Count == 2, "同日考试丢失"));
        Check("里程碑提醒与去重", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Preferences.ReminderMode = "milestones";
            var day = new DateOnly(2026, 12, 28);
            var due = Countdown.Due(fixture, day);
            Assert(due.Count == 1 && due[0].Name == "商法", "7 天提醒错误");
            fixture.ReminderLedger.Add(Countdown.ReminderKey(due[0], day));
            Assert(Countdown.Due(fixture, day).Count == 0, "同日重复提醒");
        });
        foreach (int days in new[] { 3, 1, 0 })
        {
            int offset = days;
            Check($"考前 {offset} 天提醒", () =>
            {
                var fixture = new AppData { Exams = new() { new Exam { Name = "测试", Date = today.AddDays(offset) } } };
                fixture.Preferences.ReminderMode = "milestones";
                Assert(Countdown.Due(fixture, today).Count == 1, "提醒边界错误");
            });
        }
        Check("每日汇总与跨日重新检查", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Preferences.ReminderMode = "daily";
            foreach (var e in Countdown.Due(fixture, today)) fixture.ReminderLedger.Add(Countdown.ReminderKey(e, today));
            Assert(Countdown.Due(fixture, today).Count == 0 && Countdown.Due(fixture, today.AddDays(1)).Count == 9, "每日去重错误");
        });
        Check("考试日期修改后提醒独立", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Preferences.ReminderMode = "daily";
            var exam = fixture.Exams[1]; fixture.ReminderLedger.Add(Countdown.ReminderKey(exam, today));
            exam.Date = exam.Date.AddDays(1);
            Assert(Countdown.Due(fixture, today).Any(e => e.Id == exam.Id), "修改日期未重新检查");
        });

        string fixtureDirectory = Path.Combine(directory, "verification-data", DateTime.Now.ToString("yyyyMMdd-HHmmss-ffff"));
        var store = new DataStore(fixtureDirectory);
        Check("首次运行载入默认数据", () => Assert(store.Load(out _).Exams.Count == 10, "默认数据错误"));
        Check("JSON 往返保存偏好和考试", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Preferences.Left = -120;
            fixture.Preferences.SelectedExamId = "tax"; fixture.Preferences.DisplayMode = "selected";
            store.Save(fixture);
            var loaded = store.Load(out var notice);
            Assert(notice is null && loaded.Exams[9].Name == "中级财会" && loaded.Preferences.Left == -120 && loaded.Preferences.SelectedExamId == "tax", "往返数据变化");
        });
        Check("备份生成与损坏恢复", () =>
        {
            store.Save(AppData.CreateDefault());
            Assert(File.Exists(store.FilePath + ".bak"), "未生成备份");
            File.WriteAllText(store.FilePath, "invalid-json");
            var loaded = store.Load(out var notice);
            Assert(loaded.Exams.Count == 10 && notice is not null && Directory.GetFiles(fixtureDirectory, "*.invalid-*").Length == 1, "恢复失败");
        });
        Check("主配置与备份均损坏时保留损坏文件", () =>
        {
            store.Save(AppData.CreateDefault());
            File.WriteAllText(store.FilePath, "invalid-json-2");
            File.WriteAllText(store.FilePath + ".bak", "invalid-backup");
            Assert(store.Load(out var notice).Exams.Count == 10 && notice is not null, "默认恢复失败");
        });
        Check("非法配置拒绝保存", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Preferences.Opacity = double.NaN;
            try { store.Save(fixture); throw new Exception("接受了非法透明度"); }
            catch (InvalidDataException) { }
        });
        Check("重复考试编号拒绝", () =>
        {
            var fixture = AppData.CreateDefault(); fixture.Exams[1].Id = fixture.Exams[0].Id;
            try { DataStore.Validate(fixture); throw new Exception("接受了重复编号"); }
            catch (InvalidDataException) { }
        });
        Check("非法日期编辑状态", () => Assert(new ExamDraft { DateText = "2027-02-30" }.Status == "日期待修正", "无效日期未识别"));

        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset);
        var app = new CountdownApp(signal) { Data = AppData.CreateDefault(), ShutdownMode = ShutdownMode.OnExplicitShutdown };
        FloatingWindow? floating = null;
        Check("原生浮窗构建与最近考试界面渲染", () =>
        {
            floating = new FloatingWindow(app); floating.Refresh(today);
            Assert(floating.Width == 414 && floating.Height == 254, "窗口没有为阴影保留正确的透明边距");
            Assert(!floating.Topmost && !floating.ShowActivated, "浮窗会抢焦点或置顶");
            Render(floating, Path.Combine(directory, "preview.png"));
            var frame = (FrameworkElement)floating.Content;
            Assert(frame.ActualWidth == 374 && frame.ActualHeight == 214, "阴影改变了原有内容尺寸");
            Render(floating, Path.Combine(directory, "preview-b-200.png"), 2);
            Render(floating, Path.Combine(directory, "preview-125.png"), 1.25);
            Render(floating, Path.Combine(directory, "preview-150.png"), 1.5);
        });
        Check("旧配置置顶选项自动迁移", () =>
        {
            app.Data.Preferences.Topmost = true;
            floating!.ApplyPreferences();
            Assert(!app.Data.Preferences.Topmost && !floating.Topmost, "旧版置顶状态未迁移");
        });
        Check("全部考试模式界面渲染", () =>
        {
            app.Data.Preferences.DisplayMode = "all"; floating!.Refresh(today);
            Render(floating, Path.Combine(directory, "preview-all.png"));
        });
        Check("选定历史考试模式界面渲染", () =>
        {
            app.Data.Preferences.DisplayMode = "selected"; app.Data.Preferences.SelectedExamId = "tax";
            floating!.Refresh(today); Render(floating, Path.Combine(directory, "preview-selected.png"));
        });
        Check("当天及全部结束界面构建", () =>
        {
            app.Data.Preferences.DisplayMode = "nearest";
            floating!.Refresh(new DateOnly(2027, 1, 4));
            Render(floating, Path.Combine(directory, "preview-today.png"));
            floating.Refresh(new DateOnly(2027, 1, 16));
            Render(floating, Path.Combine(directory, "preview-finished.png"));
        });
        Check("管理窗口原生控件渲染", () =>
        {
            var settings = new SettingsWindow(app);
            Render(settings, Path.Combine(directory, "preview-settings.png"));
        });
        File.WriteAllText(reportPath, JsonSerializer.Serialize(new
        {
            verifiedAt = DateTimeOffset.Now, fixtureToday = today, total = checks.Count,
            passed = checks.Count - failures, failed = failures, checks
        }, new JsonSerializerOptions { WriteIndented = true }));
        return failures == 0 ? 0 : 1;
    }

    private static void Render(Window window, string output, double scale = 1)
    {
        var content = (FrameworkElement)window.Content;
        content.Measure(new Size(window.Width, window.Height));
        content.Arrange(new Rect(0, 0, window.Width, window.Height));
        content.UpdateLayout();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        content.Measure(new Size(window.Width, window.Height));
        content.Arrange(new Rect(0, 0, window.Width, window.Height));
        content.UpdateLayout();
        var target = new RenderTargetBitmap((int)Math.Ceiling(window.Width * scale), (int)Math.Ceiling(window.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        target.Render(content);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(target));
        using var file = File.Create(output); encoder.Save(file);
    }
}
