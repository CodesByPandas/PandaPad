using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace PandaPad.Engine.Commands;

/// <summary>An app with a window open, as shown in the taskbar.</summary>
/// <param name="ProcessName">How steps find the app again ("OUTLOOK", "ms-teams").</param>
/// <param name="Title">The title of its first window.</param>
/// <param name="ExePath">The program file, for its icon and name; null if Windows won't tell.</param>
public sealed record OpenAppWindow(string ProcessName, string Title, string? ExePath);

/// <summary>Lists the apps that have a window open and brings one to the front.</summary>
public static class AppWindows
{
    /// <summary>Apps with a visible window, one entry per app, like the taskbar shows them (PandaPad left out).</summary>
    public static IReadOnlyList<OpenAppWindow> List()
    {
        var apps = new List<OpenAppWindow>();
        var own = Environment.ProcessId;
        foreach (var (window, pid) in TaskbarWindows())
        {
            if (pid == own || ProcessNameOf(pid) is not { } name) continue;
            if (apps.Any(a => a.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
            apps.Add(new OpenAppWindow(name, TitleOf(window), ExePathOf(pid)));
        }
        return apps;
    }

    /// <summary>Brings the app's window to the front (restoring it if minimized). False if the app has no window open.</summary>
    public static bool SwitchTo(string processName)
    {
        var window = Find(processName);
        if (window == IntPtr.Zero) return false;
        if (IsIconic(window)) ShowWindow(window, SwRestore);
        if (GetForegroundWindow() == window) return true;

        // Windows only lets the app that got the last input change the front window.
        Keyboard.Nudge();
        SetForegroundWindow(window);
        for (var i = 0; i < 20 && GetForegroundWindow() != window; i++) Thread.Sleep(25);
        return GetForegroundWindow() == window;
    }

    private static IntPtr Find(string processName)
    {
        foreach (var (window, pid) in TaskbarWindows())
        {
            if (ProcessNameOf(pid) is { } name && name.Equals(processName, StringComparison.OrdinalIgnoreCase)) return window;
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// Top-level windows the taskbar would show, front to back, with the process that owns each.
    /// Store apps are drawn inside an ApplicationFrameHost window; their own process is found
    /// through the inner window.
    /// </summary>
    private static List<(IntPtr Window, int Pid)> TaskbarWindows()
    {
        var result = new List<(IntPtr, int)>();
        EnumWindows((window, _) =>
        {
            if (!IsTaskbarWindow(window)) return true;
            // 0: a suspended Store app's empty frame
            if (AppPidOf(window) is var pid and not 0) result.Add((window, pid));
            return true;
        }, IntPtr.Zero);
        return result;
    }

    /// <summary>
    /// The process of the app that owns a top-level window. A Store app is drawn inside an
    /// ApplicationFrameHost window and found through the inner window; 0 if there is none (yet).
    /// </summary>
    private static int AppPidOf(IntPtr window)
    {
        GetWindowThreadProcessId(window, out var pid);
        if (ProcessNameOf((int)pid) != "ApplicationFrameHost") return (int)pid;
        var inner = 0u;
        EnumChildWindows(window, (child, _) =>
        {
            GetWindowThreadProcessId(child, out var childPid);
            if (childPid == pid) return true;
            inner = childPid;
            return false;
        }, IntPtr.Zero);
        return (int)inner;
    }

    /// <summary>
    /// The app whose window just came to the front, by process name (like <see cref="OpenAppWindow.ProcessName"/>).
    /// "" when the desktop came to the front. Null when it isn't an app's window: the taskbar,
    /// Start, Alt+Tab, a dialog, or PandaPad itself (then the phone should stay where it is).
    /// </summary>
    public static string? FrontApp(IntPtr window)
    {
        if (window == IntPtr.Zero) return null;
        var className = new StringBuilder(64);
        GetClassName(window, className, className.Capacity);
        if (className.ToString() is "Progman" or "WorkerW") return "";
        if (!IsTaskbarWindow(window)) return null;
        var pid = AppPidOf(window);
        return pid == 0 || pid == Environment.ProcessId ? null : ProcessNameOf(pid);
    }

    private static bool IsTaskbarWindow(IntPtr window)
    {
        if (!IsWindowVisible(window) || GetWindow(window, GwOwner) != IntPtr.Zero) return false;
        if ((GetWindowLongPtr(window, GwlExStyle).ToInt64() & WsExToolWindow) != 0) return false;
        if (GetWindowTextLength(window) == 0) return false;
        // Hidden by Windows (apps on another virtual desktop, background Store apps).
        return DwmGetWindowAttribute(window, DwmwaCloaked, out var cloaked, sizeof(int)) != 0 || cloaked == 0;
    }

    private static string TitleOf(IntPtr window)
    {
        var text = new StringBuilder(GetWindowTextLength(window) + 1);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }

    private static string? ProcessNameOf(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return null; // the process just ended
        }
    }

    /// <summary>Works for apps running as administrator too (where Process.MainModule throws).</summary>
    private static string? ExePathOf(int pid)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var size = 1024;
            var path = new StringBuilder(size);
            return QueryFullProcessImageName(handle, 0, path, ref size) ? path.ToString() : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private const int SwRestore = 9;
    private const uint GwOwner = 4;
    private const int GwlExStyle = -20;
    private const long WsExToolWindow = 0x80;
    private const int DwmwaCloaked = 14;
    private const uint ProcessQueryLimitedInformation = 0x1000;

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr param);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder name, int max);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int max);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
