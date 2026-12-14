using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace LotterySimulator.Services;

/// <summary>
/// Ensures only one instance of the app runs at a time, even when the
/// second launch is a copy of the executable under a different name or in a
/// different folder. The mutex and pipe names are fixed strings (never
/// derived from the exe path or process name), so copies share them.
/// A second instance signals the first over a named pipe (and, as a
/// fallback, looks its window up by title) and then exits; the first
/// instance restores and activates its window.
/// </summary>
public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = "LotterySimulator_SingleInstance";
    private const string PipeName = "LotterySimulator_ActivateInstance";

    // Every game title is "Australian Lottery Simulator - {game}" (see MainViewModel.WindowTitle).
    private const string WindowTitlePrefix = "Australian Lottery Simulator";

    private const int ConnectTimeoutMilliseconds = 200;

    private Mutex? _mutex;

    public bool IsPrimaryInstance { get; private set; }

    /// <summary>
    /// Tries to become the primary instance. Must be called (and later
    /// released via <see cref="Dispose"/>) from the same thread, which for
    /// the app is the WPF startup/UI thread.
    /// </summary>
    public bool TryAcquirePrimaryInstance()
    {
        if (IsPrimaryInstance)
            return true;

        try
        {
            _mutex ??= new Mutex(initiallyOwned: false, MutexName, out _);

            try
            {
                IsPrimaryInstance = _mutex.WaitOne(TimeSpan.Zero);
            }
            catch (AbandonedMutexException)
            {
                // The previous owner exited without releasing (e.g. it
                // crashed). The mutex is ours now, so treat this as acquired.
                IsPrimaryInstance = true;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // An existing instance we may not open (e.g. elevated) owns it.
            IsPrimaryInstance = false;
        }
        catch (IOException)
        {
            IsPrimaryInstance = false;
        }

        return IsPrimaryInstance;
    }

    /// <summary>
    /// (Primary instance) Listens on the activation pipe for the lifetime of
    /// the app. Each connection brings the window to the foreground.
    /// </summary>
    public async Task ListenForActivationAsync(Window window, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = new NamedPipeServerStream(
                    PipeName, PipeDirection.InOut, maxNumberOfServerInstances: 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

                DispatcherOperation operation = window.Dispatcher.InvokeAsync(() => ActivateWindow(window));
                await operation.Task.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (IOException)
            {
                try
                {
                    await Task.Delay(100, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
            finally
            {
                server?.Dispose();
            }
        }
    }

    /// <summary>
    /// (Second instance) Signals the primary instance to come to the
    /// foreground. Uses the pipe and also activates the window directly by
    /// title, so renamed/copied executables work even before the primary
    /// has started listening. Returns true if either path reached it.
    /// </summary>
    public bool TrySignalExistingInstance()
    {
        bool signalled = TrySignalViaPipe();
        bool activated = TryActivateWindowByTitle();
        return signalled || activated;
    }

    private static bool TrySignalViaPipe()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.None);
            client.Connect(ConnectTimeoutMilliseconds);
            client.WriteByte(0x01);
            client.Flush();
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool TryActivateWindowByTitle()
    {
        IntPtr found = IntPtr.Zero;
        int currentProcessId = Environment.ProcessId;

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd))
                return true;

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint processId);
            if (processId == (uint)currentProcessId)
                return true;

            int length = NativeMethods.GetWindowTextLength(hWnd);
            if (length <= 0)
                return true;

            var title = new StringBuilder(length + 1);
            NativeMethods.GetWindowText(hWnd, title, title.Capacity);

            if (title.ToString().StartsWith(WindowTitlePrefix, StringComparison.OrdinalIgnoreCase))
            {
                found = hWnd;
                return false; // stop enumerating
            }

            return true;
        }, IntPtr.Zero);

        if (found == IntPtr.Zero)
            return false;

        BringWindowToForeground(found);
        return true;
    }

    public static void ActivateWindow(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;

        if (!window.IsVisible)
            window.Show();

        bool wasTopmost = window.Topmost;
        try
        {
            // Briefly going topmost is the standard way to overcome the
            // foreground lock when another process asked us to activate.
            if (!wasTopmost)
                window.Topmost = true;

            window.Activate();
            window.Focus();

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero)
                BringWindowToForeground(handle);
        }
        finally
        {
            if (!wasTopmost)
                window.Topmost = false;
        }
    }

    private static bool BringWindowToForeground(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return false;

        if (NativeMethods.IsIconic(hWnd))
            NativeMethods.ShowWindow(hWnd, NativeMethods.SW_RESTORE);
        else
            NativeMethods.ShowWindow(hWnd, NativeMethods.SW_SHOW);

        uint targetThread = NativeMethods.GetWindowThreadProcessId(hWnd, out uint targetProcessId);

        // Permit the target process to move itself to the foreground.
        if (targetProcessId != 0)
            NativeMethods.AllowSetForegroundWindow(targetProcessId);

        IntPtr foreground = NativeMethods.GetForegroundWindow();
        uint foregroundThread = foreground != IntPtr.Zero
            ? NativeMethods.GetWindowThreadProcessId(foreground, out _)
            : 0;
        uint currentThread = NativeMethods.GetCurrentThreadId();

        bool attachedToForeground = false;
        bool attachedToTarget = false;
        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
                attachedToForeground = NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
            if (targetThread != 0 && targetThread != currentThread && targetThread != foregroundThread)
                attachedToTarget = NativeMethods.AttachThreadInput(currentThread, targetThread, true);

            NativeMethods.BringWindowToTop(hWnd);
            NativeMethods.SetForegroundWindow(hWnd);
            return true;
        }
        finally
        {
            if (attachedToTarget)
                NativeMethods.AttachThreadInput(currentThread, targetThread, false);
            if (attachedToForeground)
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
        }
    }

    public void Dispose()
    {
        if (_mutex is null)
            return;

        if (IsPrimaryInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Not owned by this thread; nothing to release.
            }
            catch (ObjectDisposedException)
            {
            }

            IsPrimaryInstance = false;
        }

        _mutex.Dispose();
        _mutex = null;
    }

    private static class NativeMethods
    {
        public const int SW_SHOW = 5;
        public const int SW_RESTORE = 9;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AllowSetForegroundWindow(uint dwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();
    }
}
