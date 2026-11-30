using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using PandaPad.Services;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>Lets the user pick an installed app (Start menu list) or browse for a program.</summary>
public partial class AppPickerWindow : FluentWindow
{
    // Loaded once per app run: the list takes a moment and rarely changes.
    private static List<AppEntry>? _cachedApps;

    private readonly CancellationTokenSource _iconLoading = new();
    private List<AppEntry> _apps = [];

    public AppPickerWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
        Closed += (_, _) => _iconLoading.Cancel();
    }

    /// <summary>The chosen app's name and what opens it, after the window returns true.</summary>
    public (string Name, string Target)? Result { get; private set; }

    private async Task LoadAsync()
    {
        Search.Focus();
        _apps = _cachedApps ??= await AppCatalog.LoadAppsAsync();
        Loading.Visibility = Visibility.Collapsed;
        Filter();
        // Icons fill in as they load; those of cached apps are already there.
        _ = AppCatalog.LoadIconsAsync(_apps.Where(a => a.Icon is null).ToList(), _iconLoading.Token);
    }

    private void Filter()
    {
        var words = Search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Apps.ItemsSource = _apps.Where(a => words.All(w => a.Name.Contains(w, StringComparison.CurrentCultureIgnoreCase))).ToList();
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => Filter();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => ChooseButton.IsEnabled = Apps.SelectedItem is not null;

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Apps.SelectedItem is AppEntry app) Finish(app.Name, app.Target);
    }

    private void OnChoose(object sender, RoutedEventArgs e)
    {
        if (Apps.SelectedItem is AppEntry app) Finish(app.Name, app.Target);
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = $"{Loc.Instance["ProgramsFilter"]}|*.exe;*.lnk;*.bat;*.cmd|*.*|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };
        if (dialog.ShowDialog(this) != true) return;

        var path = dialog.FileName;
        // A program's own product name reads better than its file name ("Spotify" vs "spotify").
        var name = Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)
            ? FileVersionInfo.GetVersionInfo(path).ProductName
            : null;
        Finish(string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(path) : name.Trim(), path);
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Finish(string name, string target)
    {
        Result = (name, target);
        DialogResult = true;
    }
}
