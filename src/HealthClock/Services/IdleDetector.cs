using System.Runtime.InteropServices;

namespace HealthClock.Services;

/// <summary>
/// 通过系统 API 获取用户最后一次键鼠输入距今的时长。
/// </summary>
internal static class IdleDetector
{
    private const uint LastInputInfoSize = 8;

    /// <summary>
    /// 获取当前的空闲时长。
    /// </summary>
    /// <returns>最后一次输入至今的时间间隔，调用失败时为零。</returns>
    public static TimeSpan GetIdleTime()
    {
        var info = new LastInputInfo
        {
            CbSize = Marshal.SizeOf<LastInputInfo>()
        };

        if (!GetLastInputInfo(ref info))
        {
            return TimeSpan.Zero;
        }

        var currentTicks = unchecked((uint)Environment.TickCount);
        var elapsed = unchecked(currentTicks - info.DwTime);
        return TimeSpan.FromMilliseconds(elapsed);
    }

    /// <summary>
    /// 与 Win32 LASTINPUTINFO 结构对应。
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        /// <summary>
        /// 结构体大小，调用前必须赋值。
        /// </summary>
        public int CbSize;

        /// <summary>
        /// 最后一次输入的 tick 计数。
        /// </summary>
        public uint DwTime;
    }

    /// <summary>
    /// 获取最后一次输入信息。
    /// </summary>
    /// <param name="plii">接收输入信息的结构体引用。</param>
    /// <returns>调用成功时为真。</returns>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);
}
