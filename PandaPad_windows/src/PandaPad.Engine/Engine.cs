namespace PandaPad.Engine;

/// <summary>
/// The PandaPad engine: everything that runs in the background.
/// It holds the config (layers, buttons, macros, theme), the phone connection,
/// and the commands and macro runner that carry out what a key does.
/// </summary>
/// <remarks>
/// This project deliberately has no WPF or WinForms reference: the UI depends on
/// the engine, never the other way round, so the engine stays testable and could
/// later run on its own as a background service.
/// </remarks>
public sealed class Engine
{
    public bool IsRunning { get; private set; }

    public Task StartAsync()
    {
        IsRunning = true;
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        IsRunning = false;
        return Task.CompletedTask;
    }
}
