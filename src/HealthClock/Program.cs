using HealthClock.Forms;
using HealthClock.Services;

namespace HealthClock;

/// <summary>
/// 应用程序入口，负责单实例控制、全局异常处理与托盘上下文启动。
/// </summary>
internal static class Program
{
    private const string MutexName = "HealthClock.SingleInstance.v1";
    private const string ActivationEventName = "HealthClock.Activation.v1";

    /// <summary>
    /// 应用程序主入口。
    /// </summary>
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var mutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            SignalExistingInstance();
            return;
        }

        using var activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);

        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        var context = new TrayApplicationContext();
        var listener = new Thread(() => ListenForActivation(activationEvent, context))
        {
            IsBackground = true,
            Name = "HealthClock.ActivationListener"
        };
        listener.Start();

        Application.Run(context);
    }

    /// <summary>
    /// 已有实例运行时，通过命名事件请求其打开设置窗口。
    /// </summary>
    private static void SignalExistingInstance()
    {
        try
        {
            using var activationEvent = EventWaitHandle.OpenExisting(ActivationEventName);
            activationEvent.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            MessageBox.Show(
                "健康呵护闹钟已在运行，请在任务栏通知区域查看。",
                "健康呵护闹钟",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    /// <summary>
    /// 后台线程监听外部激活请求并转发给托盘上下文。
    /// </summary>
    /// <param name="activationEvent">命名事件句柄。</param>
    /// <param name="context">托盘上下文。</param>
    private static void ListenForActivation(EventWaitHandle activationEvent, TrayApplicationContext context)
    {
        while (true)
        {
            try
            {
                if (!activationEvent.WaitOne())
                {
                    return;
                }

                context.ActivateFromExternalInstance();
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (Exception ex)
            {
                AppLogger.Error("处理外部激活请求失败", ex);
            }
        }
    }

    /// <summary>
    /// 界面线程未处理异常的统一记录与提示。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">异常事件参数。</param>
    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        AppLogger.Error("界面线程未处理异常", e.Exception);
        MessageBox.Show(
            $"程序遇到异常：{e.Exception.Message}\n详细信息已写入日志。",
            "健康呵护闹钟",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    /// <summary>
    /// 非界面线程未处理异常的统一记录。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">异常事件参数。</param>
    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        AppLogger.Error("进程未处理异常", e.ExceptionObject as Exception);
    }
}
