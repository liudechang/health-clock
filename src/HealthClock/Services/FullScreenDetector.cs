using System.Runtime.InteropServices;
using System.Text;

namespace HealthClock.Services;

/// <summary>
/// 判断当前是否处于全屏程序、演示或免打扰状态，避免提醒打扰会议与观影。
/// </summary>
internal static class FullScreenDetector
{
    private const uint MonitorDefaultToNearest = 2;
    private const int FullScreenTolerancePixels = 2;

    /// <summary>
    /// 判断当前是否应视为全屏或演示场景。
    /// </summary>
    /// <returns>处于全屏、演示或系统忙碌状态时为真。</returns>
    public static bool IsFullScreenOrPresentationActive()
    {
        if (SHQueryUserNotificationState(out var state) == 0)
        {
            if (state is QueryUserNotificationState.Busy
                or QueryUserNotificationState.RunningD3DFullScreen
                or QueryUserNotificationState.PresentationMode)
            {
                return true;
            }
        }

        return IsForegroundWindowFullScreen();
    }

    /// <summary>
    /// 检查前台窗口是否完整覆盖所在显示器，并排除桌面与任务栏窗口。
    /// </summary>
    /// <returns>前台窗口为全屏时为真。</returns>
    private static bool IsForegroundWindowFullScreen()
    {
        var handle = GetForegroundWindow();
        if (handle == IntPtr.Zero || !IsWindowVisible(handle))
        {
            return false;
        }

        if (IsShellWindow(handle))
        {
            return false;
        }

        if (!GetWindowRect(handle, out var windowRect))
        {
            return false;
        }

        var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return false;
        }

        var monitorInfo = new MonitorInfo
        {
            CbSize = Marshal.SizeOf<MonitorInfo>()
        };
        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            return false;
        }

        var screen = monitorInfo.RcMonitor;
        return windowRect.Left <= screen.Left + FullScreenTolerancePixels
            && windowRect.Top <= screen.Top + FullScreenTolerancePixels
            && windowRect.Right >= screen.Right - FullScreenTolerancePixels
            && windowRect.Bottom >= screen.Bottom - FullScreenTolerancePixels;
    }

    /// <summary>
    /// 判断窗口是否为桌面、任务栏等外壳窗口。
    /// </summary>
    /// <param name="handle">窗口句柄。</param>
    /// <returns>属于外壳窗口时为真。</returns>
    private static bool IsShellWindow(IntPtr handle)
    {
        var className = new StringBuilder(256);
        var length = GetClassName(handle, className, className.Capacity);
        if (length == 0)
        {
            return false;
        }

        var name = className.ToString();
        return name is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
    }

    /// <summary>
    /// 系统通知状态，数值来源为 Win32 QUERY_USER_NOTIFICATION_STATE。
    /// </summary>
    private enum QueryUserNotificationState
    {
        NotPresent = 1,
        Busy = 2,
        RunningD3DFullScreen = 3,
        PresentationMode = 4,
        AcceptsNotifications = 5,
        QuietTime = 6,
        App = 7
    }

    /// <summary>
    /// 与 Win32 RECT 结构对应。
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>
    /// 与 Win32 MONITORINFO 结构对应。
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int CbSize;
        public Rect RcMonitor;
        public Rect RcWork;
        public uint DwFlags;
    }

    /// <summary>
    /// 查询当前系统的通知状态。
    /// </summary>
    /// <param name="state">接收状态值。</param>
    /// <returns>返回值为零表示调用成功。</returns>
    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out QueryUserNotificationState state);

    /// <summary>
    /// 获取前台窗口句柄。
    /// </summary>
    /// <returns>前台窗口句柄，失败时为零。</returns>
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    /// <summary>
    /// 判断窗口是否可见。
    /// </summary>
    /// <param name="handle">窗口句柄。</param>
    /// <returns>窗口可见时为真。</returns>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);

    /// <summary>
    /// 获取窗口矩形。
    /// </summary>
    /// <param name="handle">窗口句柄。</param>
    /// <param name="rect">接收窗口矩形。</param>
    /// <returns>调用成功时为真。</returns>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr handle, out Rect rect);

    /// <summary>
    /// 获取窗口所在显示器。
    /// </summary>
    /// <param name="handle">窗口句柄。</param>
    /// <param name="flags">查找标志。</param>
    /// <returns>显示器句柄。</returns>
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr handle, uint flags);

    /// <summary>
    /// 获取显示器信息。
    /// </summary>
    /// <param name="monitor">显示器句柄。</param>
    /// <param name="monitorInfo">接收显示器信息。</param>
    /// <returns>调用成功时为真。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo monitorInfo);

    /// <summary>
    /// 获取窗口类名。
    /// </summary>
    /// <param name="handle">窗口句柄。</param>
    /// <param name="className">接收类名的缓冲区。</param>
    /// <param name="maxCount">缓冲区容量。</param>
    /// <returns>实际写入的字符数。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr handle, StringBuilder className, int maxCount);
}
