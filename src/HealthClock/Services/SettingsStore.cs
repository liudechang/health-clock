using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using HealthClock.Models;

namespace HealthClock.Services;

/// <summary>
/// 配置文件的加载、校验与持久化，全应用共享同一实例。
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Lazy<SettingsStore> LazyInstance = new(() => new SettingsStore());

    /// <summary>
    /// 全局唯一的配置存储实例。
    /// </summary>
    public static SettingsStore Instance => LazyInstance.Value;

    /// <summary>
    /// 配置文件完整路径。
    /// </summary>
    public string SettingsFilePath { get; }

    /// <summary>
    /// 当前生效的配置。
    /// </summary>
    public AppSettings Current { get; private set; } = new();

    /// <summary>
    /// 最近一次加载时产生的提示信息，正常情况下为空。
    /// </summary>
    public string? LastLoadWarning { get; private set; }

    /// <summary>
    /// 私有构造函数，完成路径初始化与首次加载。
    /// </summary>
    private SettingsStore()
    {
        SettingsFilePath = Path.Combine(AppPaths.EnsureDataDirectory(), "settings.json");
        Load();
    }

    /// <summary>
    /// 从磁盘加载配置，文件缺失时写入默认配置，文件损坏时备份并以默认配置恢复。
    /// </summary>
    public void Load()
    {
        LastLoadWarning = null;
        if (!File.Exists(SettingsFilePath))
        {
            Current = CreateDefault();
            Save();
            return;
        }

        try
        {
            var json = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            if (loaded is null)
            {
                throw new JsonException("配置文件内容为空");
            }
            loaded.Normalize();
            Current = loaded;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            var backupPath = BackupBrokenFile();
            Current = CreateDefault();
            LastLoadWarning = backupPath is null
                ? "配置文件无法读取，已重置为默认设置。"
                : $"配置文件无法解析，已重置为默认设置，原文件已备份至 {backupPath}。";
            AppLogger.Error("加载配置文件失败，已重置为默认设置", ex);
            Save();
        }
    }

    /// <summary>
    /// 用新配置替换当前配置并立即写入磁盘。
    /// </summary>
    /// <param name="settings">新的配置实例。</param>
    /// <exception cref="IOException">磁盘写入失败。</exception>
    /// <exception cref="UnauthorizedAccessException">无权限写入配置文件。</exception>
    public void Replace(AppSettings settings)
    {
        settings.Normalize();
        Current = settings;
        Save();
    }

    /// <summary>
    /// 将当前配置写入磁盘，采用临时文件替换保证写入原子性。
    /// </summary>
    /// <exception cref="IOException">磁盘写入失败。</exception>
    /// <exception cref="UnauthorizedAccessException">无权限写入配置文件。</exception>
    public void Save()
    {
        Current.Normalize();
        var directory = Path.GetDirectoryName(SettingsFilePath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new InvalidOperationException("配置文件路径无效");
        }
        Directory.CreateDirectory(directory);
        var tempPath = SettingsFilePath + ".tmp";
        var json = JsonSerializer.Serialize(Current, SerializerOptions);
        File.WriteAllText(tempPath, json, Encoding.UTF8);
        File.Move(tempPath, SettingsFilePath, true);
    }

    /// <summary>
    /// 创建默认配置，包含默认活动清单。
    /// </summary>
    /// <returns>可直接使用的默认配置。</returns>
    private static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            Activities = DefaultActivities.Create()
        };
    }

    /// <summary>
    /// 将损坏的配置文件重命名备份。
    /// </summary>
    /// <returns>备份文件路径，备份失败时返回空。</returns>
    private string? BackupBrokenFile()
    {
        try
        {
            var backupPath = Path.Combine(
                AppPaths.DataDirectory,
                $"settings.corrupt-{DateTime.Now:yyyyMMddHHmmss}.json");
            File.Move(SettingsFilePath, backupPath, true);
            return backupPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLogger.Warn($"备份损坏配置失败：{ex.Message}");
            return null;
        }
    }
}
