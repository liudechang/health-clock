using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using HealthClock.Models;

namespace HealthClock.Services;

/// <summary>
/// 每日提醒与休息次数的统计，按日期自动归零并持久化。
/// </summary>
public sealed class AppStatistics
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// 统计文件路径，不参与序列化。
    /// </summary>
    [JsonIgnore]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// 统计所属日期，格式为 yyyy-MM-dd。
    /// </summary>
    public string Date { get; set; } = string.Empty;

    /// <summary>
    /// 今日弹出的提醒次数。
    /// </summary>
    public int ReminderCount { get; set; }

    /// <summary>
    /// 今日完成的休息次数。
    /// </summary>
    public int RestCount { get; set; }

    /// <summary>
    /// 今日推迟次数。
    /// </summary>
    public int PostponeCount { get; set; }

    /// <summary>
    /// 今日跳过次数。
    /// </summary>
    public int SkipCount { get; set; }

    /// <summary>
    /// 从磁盘加载统计数据，文件缺失或损坏时返回全新的今日统计。
    /// </summary>
    /// <returns>可直接使用的统计实例。</returns>
    public static AppStatistics Load()
    {
        var path = Path.Combine(AppPaths.EnsureDataDirectory(), "statistics.json");
        AppStatistics statistics;

        if (File.Exists(path))
        {
            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                statistics = JsonSerializer.Deserialize<AppStatistics>(json, SerializerOptions)
                    ?? new AppStatistics();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                AppLogger.Warn($"读取统计数据失败，已从零开始统计：{ex.Message}");
                statistics = new AppStatistics();
            }
        }
        else
        {
            statistics = new AppStatistics();
        }

        statistics.FilePath = path;
        statistics.EnsureToday();
        return statistics;
    }

    /// <summary>
    /// 记录一次用户动作，并在跨天后自动重置计数。
    /// </summary>
    /// <param name="action">用户动作。</param>
    public void Record(ReminderAction action)
    {
        EnsureToday();
        switch (action)
        {
            case ReminderAction.Shown:
                ReminderCount++;
                break;
            case ReminderAction.RestCompleted:
                RestCount++;
                break;
            case ReminderAction.Postponed:
                PostponeCount++;
                break;
            case ReminderAction.Skipped:
                SkipCount++;
                break;
            case ReminderAction.RestStarted:
                break;
        }
        Save();
    }

    /// <summary>
    /// 生成用于托盘菜单的统计摘要。
    /// </summary>
    /// <returns>一行中文统计文本。</returns>
    public string ToSummary()
    {
        return $"今日：提醒 {ReminderCount} 次 · 休息 {RestCount} 次 · 推迟 {PostponeCount} 次 · 跳过 {SkipCount} 次";
    }

    /// <summary>
    /// 若日期已变化，则把全部计数归零。
    /// </summary>
    private void EnsureToday()
    {
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        if (string.Equals(Date, today, StringComparison.Ordinal))
        {
            return;
        }

        Date = today;
        ReminderCount = 0;
        RestCount = 0;
        PostponeCount = 0;
        SkipCount = 0;
    }

    /// <summary>
    /// 将统计数据写入磁盘，写入失败仅记录日志，不影响提醒功能。
    /// </summary>
    private void Save()
    {
        if (string.IsNullOrEmpty(FilePath))
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(this, SerializerOptions);
            File.WriteAllText(FilePath, json, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLogger.Warn($"保存统计数据失败：{ex.Message}");
        }
    }
}
