using System.Reflection;

namespace HealthClock.Services;

/// <summary>
/// 从程序集嵌入资源加载应用图标。
/// </summary>
public static class AppIconProvider
{
    private const string ResourceName = "HealthClock.app.ico";

    /// <summary>
    /// 加载嵌入的应用图标。
    /// </summary>
    /// <returns>应用图标，资源缺失时回退到系统应用图标。</returns>
    public static Icon Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            AppLogger.Warn($"未找到嵌入图标资源 {ResourceName}，使用系统默认图标");
            return (Icon)SystemIcons.Application.Clone();
        }

        return new Icon(stream);
    }
}
