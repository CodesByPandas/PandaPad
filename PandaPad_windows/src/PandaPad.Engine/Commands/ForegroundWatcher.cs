using System.Runtime.InteropServices;

namespace PandaPad.Engine.Commands;

/// <summary>
/// Tells when another app comes to the front on this PC, the moment Windows switches (no
/// polling). Must be created on a thread with a message loop (the UI thread); the event is raised there.
/// </summary>
public sealed class ForegroundWatcher : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WinEventOutOfContext = 0x0000;
    private const uint WinEventSkipOwnProcess = 0x0002;

    // Kept in a field: Windows calls it later, so the garbage collector must not free it.
    private readonly WinEventProc _callback;
    private IntPtr _hook;

    public ForegroundWatcher()
    {
        _callback = OnEvent;
        _hook = SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero, _callback, 0, 0,
            WinEventOutOfContext | WinEventSkipOwnProcess);
        Current = AppWindows.FrontApp(GetForegroundWindow()) ?? "";
    }

    /// <summary>
    /// The app in front, by process name; "" for the desktop (or nothing known yet). Windows that
    /// aren't an app's (taskbar, Start, dialogs, PandaPad) don't change it.
    /// </summary>
    public string Current { get; private set; }

    /// <summary>Raised when <see cref="Current"/> changes.</summary>
    public event Action<string>? Changed;

    private void OnEvent(IntPtr hook, uint eventType, IntPtr window, int objectId, int childId, uint thread, uint time)
    {
        if (AppWindows.FrontApp(window) is not { } app || app.Equals(Current, StringComparison.OrdinalIgnoreCase)) return;
        Current = app;
        Changed?.Invoke(app);
    }

    public void Dispose()
    {
        if (_hook == IntPtr.Zero) return;
        UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
    }

    private delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}
