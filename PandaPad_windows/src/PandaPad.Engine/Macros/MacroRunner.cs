using System.Collections.Concurrent;
using PandaPad.Engine.Actions;
using PandaPad.Engine.Commands;
using PandaPad.Engine.Layout;

namespace PandaPad.Engine.Macros;

/// <summary>
/// Runs a key's macro in the background. Typing a long text takes a moment; pressing the key
/// again while it runs stops it.
/// </summary>
public sealed class MacroRunner
{
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _running = new();

    /// <summary>
    /// Starts <paramref name="command"/> for <paramref name="key"/> (e.g. "layer:key"). If that
    /// key's macro is still running, stops it instead and returns null. The task's result says
    /// whether the command could be done.
    /// </summary>
    public Task<bool>? Toggle(string key, MacroCommand command)
    {
        if (_running.TryRemove(key, out var running))
        {
            // It may have finished (and been disposed) at this very moment; then there's nothing to stop.
            try { running.Cancel(); } catch (ObjectDisposedException) { }
            return null;
        }
        var cancel = new CancellationTokenSource();
        _running[key] = cancel;
        return Task.Run(() =>
        {
            try
            {
                return Run(command, cancel.Token);
            }
            finally
            {
                // Only forget it if it's still this run (not one started after a cancel).
                _running.TryRemove(new KeyValuePair<string, CancellationTokenSource>(key, cancel));
                cancel.Dispose();
            }
        });
    }

    public bool IsRunning(string key) => _running.ContainsKey(key);

    /// <summary>Carries out the command. False if it couldn't be done (e.g. the app isn't open).</summary>
    public static bool Run(MacroCommand command, CancellationToken cancel = default)
    {
        if (!command.IsUsable || cancel.IsCancellationRequested) return false;
        return command.Type switch
        {
            MacroCommand.SwitchToApp => AppWindows.SwitchTo(command.Target),
            MacroCommand.Shortcut => Keyboard.PressShortcut(command.Keys!),
            MacroCommand.TypeText => Keyboard.TypeText(command.Text, cancel),
            MacroCommand.Media => Keyboard.PressMedia(command.Target),
            MacroCommand.OpenPath => ActionRunner.Run(new PadAction { Type = PadAction.OpenPath, Target = command.Target }),
            _ => false,
        };
    }
}
