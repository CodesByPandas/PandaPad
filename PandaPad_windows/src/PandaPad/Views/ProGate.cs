using System.Windows;
using PandaPad.Services;
using PandaPad.Views.Pages;

namespace PandaPad.Views;

/// <summary>
/// Asks for Pro before a Pro feature is used. With Pro unlocked (always in builds from source)
/// it lets the feature through; otherwise it says what the feature needs, with the way to the
/// supporter key.
/// </summary>
public static class ProGate
{
    /// <summary>
    /// True when Pro is unlocked. Otherwise shows what <paramref name="featureKey"/> (a text that
    /// names the feature) needs and returns false.
    /// </summary>
    public static async Task<bool> AllowAsync(FrameworkElement from, string featureKey)
    {
        if (App.Pro.IsUnlocked) return true;

        var dialog = new Wpf.Ui.Controls.MessageBox
        {
            Title = Loc.Instance["ProFeatureTitle"],
            Content = new System.Windows.Controls.TextBlock
            {
                Text = Loc.Instance[featureKey] + "\n\n" + Loc.Instance["SupportText"],
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 420,
            },
            PrimaryButtonText = Loc.Instance["BuyBeer"],
            SecondaryButtonText = Loc.Instance["EnterKey"],
            CloseButtonText = Loc.Instance["Cancel"],
        };
        switch (await dialog.ShowDialogAsync())
        {
            case Wpf.Ui.Controls.MessageBoxResult.Primary:
                ProLicense.OpenDonatePage();
                break;
            case Wpf.Ui.Controls.MessageBoxResult.Secondary:
                (Window.GetWindow(from) as MainWindow)?.ShowPage(typeof(SettingsPage));
                break;
        }
        return false;
    }
}
