using System.Windows;
using System.Windows.Controls;
using PandaPad.Services;

namespace PandaPad.Views.Pages;

public partial class SettingsPage : Page
{
    private bool _fillingLanguages;

    public SettingsPage()
    {
        InitializeComponent();
        FillLanguages();
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
        ShowThanks();

        // "System default" is itself translated, so refill the list after a language change.
        Loc.Instance.LanguageChanged += FillLanguages;
        Loc.Instance.LanguageChanged += ShowThanks;
        Unloaded += (_, _) =>
        {
            Loc.Instance.LanguageChanged -= FillLanguages;
            Loc.Instance.LanguageChanged -= ShowThanks;
        };
    }

    // ---- Updates ----

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } window) await App.Updates.CheckNowAsync(window);
    }

    // ---- Support PandaPad ----

    private void ShowThanks() =>
        ThanksText.Text = App.Pro.SupporterName is { } name ? string.Format(Loc.Instance["ProThanks"], name) : "";

    private void OnBuyBeer(object sender, RoutedEventArgs e) => ProLicense.OpenDonatePage();

    private void OnKeyChanged(object sender, TextChangedEventArgs e) => KeyProblem.Visibility = Visibility.Collapsed;

    private void OnActivate(object sender, RoutedEventArgs e)
    {
        if (App.Pro.Activate(KeyBox.Text))
        {
            KeyBox.Text = "";
            ShowThanks();
        }
        else
        {
            KeyProblem.Visibility = Visibility.Visible;
        }
    }

    private void OnRemoveKey(object sender, RoutedEventArgs e) => App.Pro.RemoveKey();

    private void FillLanguages()
    {
        _fillingLanguages = true;
        LanguageBox.Items.Clear();
        LanguageBox.Items.Add(new ComboBoxItem { Content = Loc.Instance["SystemDefault"], Tag = null });
        foreach (var (code, name) in Loc.Languages)
            LanguageBox.Items.Add(new ComboBoxItem { Content = name, Tag = code });

        LanguageBox.SelectedItem = LanguageBox.Items.Cast<ComboBoxItem>()
            .First(item => (string?)item.Tag == Loc.Instance.LanguageCode);
        _fillingLanguages = false;
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_fillingLanguages || LanguageBox.SelectedItem is not ComboBoxItem item) return;
        var code = (string?)item.Tag;
        if (code == Loc.Instance.LanguageCode) return;

        App.Settings.Language = code;
        App.Settings.Save();
        // Deferred: changing the language refills this ComboBox, which must not
        // happen inside its own SelectionChanged.
        Dispatcher.BeginInvoke(() => Loc.Instance.LanguageCode = code);
    }

    private void OnAutostartClick(object sender, RoutedEventArgs e)
    {
        Autostart.IsEnabled = AutostartSwitch.IsChecked == true;
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
    }
}
