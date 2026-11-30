using System.ComponentModel;
using System.Diagnostics;
using PandaPad.Engine.Layout;

namespace PandaPad.Engine.Actions;

/// <summary>Carries out a key's action on this PC.</summary>
public static class ActionRunner
{
    private const string AppsFolderPrefix = @"shell:AppsFolder\";

    /// <summary>Runs <paramref name="action"/>. Returns false if it couldn't be started (e.g. the app was uninstalled).</summary>
    public static bool Run(PadAction? action)
    {
        if (action is null || string.IsNullOrWhiteSpace(action.Target)) return false;
        try
        {
            switch (action.Type)
            {
                case PadAction.OpenApp when action.Target.StartsWith(AppsFolderPrefix, StringComparison.OrdinalIgnoreCase):
                    // Start menu apps (desktop and Store) open through the shell, the way the Start menu does it.
                    using (Process.Start(new ProcessStartInfo("explorer.exe", $"\"{action.Target}\"") { UseShellExecute = true })) { }
                    return true;

                case PadAction.OpenApp:
                    // A program or shortcut picked with "Browse…".
                    using (Process.Start(new ProcessStartInfo(action.Target)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(action.Target) ?? "",
                    })) { }
                    return true;

                case PadAction.OpenUrl when WebAddress.Parse(action.Target) is { } url:
                    // Checked again here: only http/https ever reaches the shell.
                    using (Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true })) { }
                    return true;

                case PadAction.OpenPath when Directory.Exists(action.Target):
                    // Folders open in File Explorer.
                    using (Process.Start(new ProcessStartInfo("explorer.exe", $"\"{action.Target}\"") { UseShellExecute = true })) { }
                    return true;

                case PadAction.OpenPath when File.Exists(action.Target):
                    // Files open in the app Windows uses for them.
                    using (Process.Start(new ProcessStartInfo(action.Target)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(action.Target) ?? "",
                    })) { }
                    return true;

                default:
                    return false;
            }
        }
        catch (Exception e) when (e is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return false;
        }
    }
}
