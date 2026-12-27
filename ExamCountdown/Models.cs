using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ExamCountdown;

public sealed class Exam
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Period { get; set; } = "";
}

public sealed class Preferences
{
    public bool Topmost { get; set; } = false;
    public double Opacity { get; set; } = 1;
    public string DisplayMode { get; set; } = "nearest";
    public string? SelectedExamId { get; set; }
    public string ReminderMode { get; set; } = "off";
    public bool StartWithWindows { get; set; }
    public double? Left { get; set; }
    public double? Top { get; set; }
}

public sealed class AppData
{
    public int Version { get; set; } = 1;
    public List<Exam> Exams { get; set; } = new();
    public Preferences Preferences { get; set; } = new();
    public HashSet<string> ReminderLedger { get; set; } = new();

    public static AppData CreateDefault() => new()
    {
        Exams = new()
        {
            Make("tax", "税法", 2026, 12, 1, "第 9–11 节"),
            Make("business-law", "商法", 2027, 1, 4, "第 5–7 节"),
            Make("marketing", "营销原理", 2027, 1, 6, "第 5–7 节"),
            Make("marxism", "马原", 2027, 1, 7, "第 5–7 节"),
            Make("statistics", "概率统计", 2027, 1, 8, "第 2–4 节"),
            Make("organization", "组织行为", 2027, 1, 9, "第 5–7 节"),
            Make("sociology", "社会学", 2027, 1, 11, "第 2–4 节"),
            Make("python", "Python 基础", 2027, 1, 12, "第 5–7 节"),
            Make("finance", "财务管理", 2027, 1, 13, "第 2–4 节"),
            Make("accounting", "中级财会", 2027, 1, 15, "第 2–4 节")
        }
    };

    private static Exam Make(string id, string name, int y, int m, int d, string period) =>
        new() { Id = id, Name = name, Date = new DateOnly(y, m, d), Period = period };
}

public static class Countdown
{
    public static int Days(Exam exam, DateOnly today) => exam.Date.DayNumber - today.DayNumber;
    public static List<Exam> Upcoming(IEnumerable<Exam> exams, DateOnly today) =>
        exams.Where(e => e.Date >= today).OrderBy(e => e.Date).ThenBy(e => e.Name, StringComparer.CurrentCulture).ToList();
    public static string Label(Exam exam, DateOnly today)
    {
        int days = Days(exam, today);
        return days < 0 ? $"已过 {-days} 天" : days == 0 ? "今天考试" : $"还剩 {days} 天";
    }
    public static string DateLabel(Exam exam) => exam.Date.ToString("MM 月 dd 日", CultureInfo.InvariantCulture)
        + " · 周" + "日一二三四五六"[(int)exam.Date.DayOfWeek];
    public static string ReminderKey(Exam exam, DateOnly today) => $"{today:yyyy-MM-dd}|{exam.Id}|{exam.Date:yyyy-MM-dd}";
    public static List<Exam> Due(AppData data, DateOnly today) => Upcoming(data.Exams, today)
        .Where(e => data.Preferences.ReminderMode == "daily" ||
            (data.Preferences.ReminderMode == "milestones" && Days(e, today) is 7 or 3 or 1 or 0))
        .Where(e => !data.ReminderLedger.Contains(ReminderKey(e, today))).ToList();
}

public sealed class DataStore
{
    public string DirectoryPath { get; }
    public string FilePath => Path.Combine(DirectoryPath, "exams.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public DataStore(string? directory = null) => DirectoryPath = directory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExamCountdown");

    public AppData Load(out string? notice)
    {
        notice = null;
        if (!File.Exists(FilePath)) return AppData.CreateDefault();
        try { return Read(FilePath); }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        {
            string originalError = ex.Message;
            try
            {
                var backup = Read(FilePath + ".bak");
                notice = "配置文件读取失败，已使用上一次保存的备份。原文件保留在：\n" + FilePath + "\n" + originalError;
                PreserveInvalid();
                return backup;
            }
            catch (Exception backupEx) when (backupEx is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
            {
                PreserveInvalid();
                notice = "配置文件与备份读取失败，已载入原始考试表。损坏文件已保留在数据目录中：\n" + DirectoryPath + "\n" + originalError;
                return AppData.CreateDefault();
            }
        }
    }

    private void PreserveInvalid()
    {
        File.Move(FilePath, FilePath + ".invalid-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-ffff"));
    }

    public void Save(AppData data)
    {
        Validate(data);
        Directory.CreateDirectory(DirectoryPath);
        string temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(data, Options));
        if (File.Exists(FilePath)) File.Replace(temporary, FilePath, FilePath + ".bak", true);
        else File.Move(temporary, FilePath);
    }

    private static AppData Read(string path)
    {
        var data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("配置内容为空。");
        Validate(data);
        return data;
    }

    public static void Validate(AppData data)
    {
        if (data.Version != 1 || data.Exams is null || data.Preferences is null || data.ReminderLedger is null)
            throw new InvalidDataException("配置结构或版本不正确。");
        if (data.Exams.Any(e => e is null || string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.Name)
            || e.Name.Length > 60 || e.Period is null || e.Period.Length > 60 || e.Date.Year < 1900)
            || data.Exams.Select(e => e.Id).Distinct().Count() != data.Exams.Count)
            throw new InvalidDataException("考试名称、日期、节次或编号不正确。");
        var p = data.Preferences;
        if (p.DisplayMode is not ("nearest" or "all" or "selected") || p.ReminderMode is not ("milestones" or "daily" or "off")
            || !double.IsFinite(p.Opacity) || p.Opacity < 0.65 || p.Opacity > 1
            || (p.Left.HasValue && !double.IsFinite(p.Left.Value)) || (p.Top.HasValue && !double.IsFinite(p.Top.Value)))
            throw new InvalidDataException("显示或提醒设置不正确。");
    }
}
