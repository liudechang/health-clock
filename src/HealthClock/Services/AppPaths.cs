namespace HealthClock.Services;

/// <summary>
/// 定义应用本地数据目录与日志目录。
/// </summary>
internal static class AppPaths
{
    /// <summary>
    /// 应用数据根目录，位于当前用户的漫游配置目录下。
    /// </summary>
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HealthClock");

    /// <summary>
    /// 日志目录。
    /// </summary>
    public static string LogDirectory => Path.Combine(DataDirectory, "logs");

    /// <summary>
    /// 确保数据根目录存在并返回路径。
    /// </summary>
    /// <returns>已存在的数据根目录路径。</returns>
    public static string EnsureDataDirectory()
    {
        Directory.CreateDirectory(DataDirectory);
        return DataDirectory;
    }
}
