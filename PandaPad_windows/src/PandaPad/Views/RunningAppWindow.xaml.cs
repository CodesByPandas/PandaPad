using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using PandaPad.Engine.Commands;
using PandaPad.Services;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>An open app in the list.</summary>
public sealed class RunningAppEntry(string processName, string name, string title, string? exePath) : INotifyPropertyChanged
{
    private ImageSource? _icon;

    public string ProcessName { get; } = processName;
    public string Name { get; } = name;
    public string Title { get; } = title;
    public string? ExePath { get; } = exePath;

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// Picks an app for "Switch to" and "Wait until open" steps: from the apps open right now, or
/// by its program file. The result is the program's process name plus a readable name.
/// </summary>
public partial class RunningAppWindow : FluentWindow
{
    public RunningAppWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
    }

    /// <summary>(process name, readable name, program file for its icon), after the window returns true.</summary>
    public (string ProcessName, string Name, string? ExePath)? Result { get; private set; }

    private void Load()
    {
        var apps = AppWindows.List()
            .Select(a => new RunningAppEntry(a.ProcessName, ReadableName(a.ExePath) ?? a.ProcessName, a.Title, a.ExePath))
            .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        Apps.ItemsSource = apps;
        Empty.Visibility = apps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var app in apps.Where(a => a.ExePath is not null))
        {
            _ = SetIconAsync(app);
        }
    }

    private static async Task SetIconAsync(RunningAppEntry app) => app.Icon = await AppCatalog.IconImageAsync(app.ExePath!);

    /// <summary>"Microsoft Outlook" rather than "OUTLOOK": the program's own description.</summary>
    private static string? ReadableName(string? exePath)
    {
        if (exePath is null) return null;
        try
        {
            var info = FileVersionInfo.GetVersionInfo(exePath);
            var name = string.IsNullOrWhiteSpace(info.FileDescription) ? info.ProductName : info.FileDescription;
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => Load();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => ChooseButton.IsEnabled = Apps.SelectedItem is not null;

    private void OnDoubleClick(object sender, MouseButtonEventArgs e) => OnChoose(sender, e);

    private void OnChoose(object sender, RoutedEventArgs e)
    {
        if (Apps.SelectedItem is not RunningAppEntry app) return;
        Result = (app.ProcessName, app.Name, app.ExePath);
        DialogResult = true;
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = $"{Loc.Instance["ProgramsFilter"]}|*.exe",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };
        if (dialog.ShowDialog(this) != true) return;
        // Windows names the process after the program file: "C:\…\OUTLOOK.EXE" runs as "OUTLOOK".
        var process = Path.GetFileNameWithoutExtension(dialog.FileName);
        Result = (process, ReadableName(dialog.FileName) ?? process, dialog.FileName);
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
