using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace PandaPad.Services;

/// <summary>
/// Light or dark from Windows, with PandaPad's Bamboo Green as the accent
/// (instead of the user's Windows accent color). Colors: pandapad_branding/README.md.
/// </summary>
public static class BrandTheme
{
    public static readonly Color BambooGreen = Color.FromRgb(0x4F, 0x8F, 0x32);

    /// <summary>Whether PandaPad (following Windows) is in dark mode right now.</summary>
    public static bool IsDark => ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

    /// <summary>Raised after Windows switched between light and dark (the phone may follow it).</summary>
    public static event Action? Changed;

    public static void Apply()
    {
        ApplicationThemeManager.ApplySystemTheme(updateAccent: false);
        ApplyAccent(ApplicationThemeManager.GetAppTheme());
        // Windows switching light/dark re-applies the theme; keep the green accent.
        ApplicationThemeManager.Changed += (theme, _) =>
        {
            ApplyAccent(theme);
            Changed?.Invoke();
        };
    }

    /// <summary>Follows Windows' light/dark changes while the window exists.</summary>
    public static void Watch(Window window) =>
        SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, updateAccents: false);

    private static void ApplyAccent(ApplicationTheme theme) =>
        ApplicationAccentColorManager.Apply(BambooGreen, theme);
}
