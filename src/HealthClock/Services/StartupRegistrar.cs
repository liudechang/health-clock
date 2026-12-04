using System.Security;
using Microsoft.Win32;

namespace HealthClock.Services;

/// <summary>
/// 管理当前用户的开机自启动注册表项。
/// </summary>
public static class StartupRegistrar
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "HealthClock";

    /// <summary>
    /// 当前进程可执行文件的完整路径。
    /// </summary>
    public static string ExecutablePath =>
        Environment.ProcessPath ?? Application.ExecutablePath;

    /// <summary>
    /// 判断注册表中是否存在开机自启动项。
    /// </summary>
    /// <returns>存在有效启动项时为真。</returns>
    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        var value = key?.GetValue(ValueName) as string;
        return !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// 按期望状态写入或删除开机自启动项。
    /// </summary>
    /// <param name="enabled">为真则写入，为假则删除。</param>
    /// <param name="error">失败时的错误说明。</param>
    /// <returns>操作成功时为真。</returns>
    public static bool TrySetEnabled(bool enabled, out string? error)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (key is null)
            {
                error = "无法打开当前用户的启动项注册表键。";
                return false;
            }

            if (enabled)
            {
                key.SetValue(ValueName, BuildCommand(), RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, false);
            }

            error = null;
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            error = ex.Message;
            AppLogger.Error("写入开机自启动项失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 启动时校验注册表项与期望状态、当前可执行文件路径是否一致，不一致则修复。
    /// </summary>
    /// <param name="desiredEnabled">期望的开机自启动状态。</param>
    /// <param name="error">修复失败时的错误说明。</param>
    /// <returns>校验或修复成功时为真。</returns>
    public static bool EnsureRegistered(bool desiredEnabled, out string? error)
    {
        error = null;
        if (!desiredEnabled)
        {
            if (!IsEnabled())
            {
                return true;
            }
            return TrySetEnabled(false, out error);
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        var currentValue = key?.GetValue(ValueName) as string;
        if (string.Equals(currentValue, BuildCommand(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return TrySetEnabled(true, out error);
    }

    /// <summary>
    /// 构造写入注册表的启动命令行，路径带引号以兼容空格。
    /// </summary>
    /// <returns>可直接写入 Run 键的命令字符串。</returns>
    private static string BuildCommand()
    {
        return $"\"{ExecutablePath}\"";
    }
}
