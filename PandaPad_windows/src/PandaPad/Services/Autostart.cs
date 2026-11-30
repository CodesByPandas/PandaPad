using System.IO;
using Microsoft.Win32;

namespace PandaPad.Services;

/// <summary>Start with Windows, through the current user's Run key (no admin rights needed).</summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PandaPad";

    /// <summary>Passed when Windows starts PandaPad at sign-in, so it starts in the tray.</summary>
    public const string HiddenArg = "--hidden";

    private static string Command => $"\"{Environment.ProcessPath}\" {HiddenArg}";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string value
                && string.Equals(value, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(ValueName, Command);
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    /// <summary>
    /// On by default: turned on the first time PandaPad runs. After that the user's choice in
    /// Settings is kept; if PandaPad was moved or reinstalled elsewhere, the entry is pointed at
    /// this copy so it keeps starting with Windows.
    /// </summary>
    public static void ApplyDefault(AppSettings settings)
    {
        try
        {
            if (!settings.StartupConfigured)
            {
                IsEnabled = true;
                settings.StartupConfigured = true;
                settings.Save();
            }
            else if (HasEntry && !IsEnabled)
            {
                IsEnabled = true;
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // A locked-down registry must not stop the app; the switch in Settings shows the real state.
        }
    }

    /// <summary>Whether there is a PandaPad startup entry at all, whatever program it points to.</summary>
    private static bool HasEntry
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }
    }
}
