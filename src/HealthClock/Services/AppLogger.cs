using System.Diagnostics;
using System.Text;

namespace HealthClock.Services;

/// <summary>
/// 轻量级文件日志，按天写入应用数据目录下的 logs 文件夹。
/// </summary>
internal static class AppLogger
{
    private static readonly object SyncRoot = new();

    /// <summary>
    /// 写入信息级日志。
    /// </summary>
    /// <param name="message">日志正文。</param>
    public static void Info(string message)
    {
        Write("INFO", message, null);
    }

    /// <summary>
    /// 写入警告级日志。
    /// </summary>
    /// <param name="message">日志正文。</param>
    public static void Warn(string message)
    {
        Write("WARN", message, null);
    }

    /// <summary>
    /// 写入错误级日志，可附带异常堆栈。
    /// </summary>
    /// <param name="message">日志正文。</param>
    /// <param name="exception">关联异常，可为空。</param>
    public static void Error(string message, Exception? exception = null)
    {
        Write("ERROR", message, exception);
    }

    /// <summary>
    /// 执行实际的日志落盘操作，任何写入异常都会被忽略以避免递归故障。
    /// </summary>
    /// <param name="level">日志级别。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="exception">关联异常，可为空。</param>
    private static void Write(string level, string message, Exception? exception)
    {
        try
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(AppPaths.LogDirectory);
                var filePath = Path.Combine(AppPaths.LogDirectory, $"app-{DateTime.Now:yyyyMMdd}.log");
                var builder = new StringBuilder();
                builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                builder.Append(" [").Append(level).Append("] ");
                builder.Append(message);
                builder.AppendLine();
                if (exception is not null)
                {
                    builder.AppendLine(exception.ToString());
                }
                File.AppendAllText(filePath, builder.ToString(), Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"日志写入失败：{ex.Message}");
        }
    }
}
