using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows;
using PandaPad.Engine.Updates;
using PandaPad.Views;

namespace PandaPad.Services;

/// <summary>
/// Updates for the official PandaPad.exe from the GitHub releases (App.Updates). Checks shortly
/// after start and from Settings; nothing is downloaded or changed until the user says
/// "Update now". Builds from source never update themselves (they're updated with git).
/// </summary>
public sealed class AppUpdates : INotifyPropertyChanged
{
    /// <summary>Given to a new version started right after an update: it waits for this one to close.</summary>
    public const string UpdatedArg = "--updated";

    /// <summary>How long after starting the first check waits, so it doesn't slow down signing in.</summary>
    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(30);

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly Updater _updater = new(Http);
    private UpdateInfo? _available;
    private string _status = "";
    private bool _isBusy;

    /// <summary>Found by the check at start while the window was closed: asked when the window opens.</summary>
    private bool _askWhenShown;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The official download updates itself; a build from source doesn't.</summary>
    public static bool IsSupported => !ProLicense.IsSourceBuild && Environment.ProcessPath is not null;

    /// <summary><see cref="IsSupported"/> for bindings.</summary>
    public bool CanUpdate => IsSupported;

    /// <summary>The version running now, e.g. 1.0.1.</summary>
    public static Version Current => typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0);

    /// <summary>"Version 1.0.1", for Settings.</summary>
    public string CurrentText => string.Format(Loc.Instance["AboutVersion"], Current.ToString(3));

    /// <summary>What the last check found ("PandaPad is up to date", "Couldn't reach GitHub", …).</summary>
    public string Status
    {
        get => _status;
        private set { _status = value; Raise(); Raise(nameof(HasStatus)); }
    }

    public bool HasStatus => Status.Length > 0;

    /// <summary>A check or download is running: the "Check for updates" button waits.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set { _isBusy = value; Raise(); Raise(nameof(IsIdle)); }
    }

    public bool IsIdle => !IsBusy;

    /// <summary>
    /// After start: removes what the last update left behind, then checks quietly after a short
    /// wait. If there's an update, asks now if the window is open, otherwise when it's next shown.
    /// </summary>
    public async void StartBackgroundCheck(Func<Window?> visibleWindow)
    {
        if (!IsSupported) return;
        Updater.CleanUp(Environment.ProcessPath!);
        await Task.Delay(FirstCheckDelay);
        if (!await CheckAsync(quiet: true)) return;
        if (visibleWindow() is { } window) await AskAsync(window);
        else _askWhenShown = true;
    }

    /// <summary>Called when the main window is shown: asks about an update found while it was closed.</summary>
    public async void OnWindowShown(Window window)
    {
        if (!_askWhenShown) return;
        _askWhenShown = false;
        await AskAsync(window);
    }

    /// <summary>"Check for updates" in Settings: checks, and asks when there's an update.</summary>
    public async Task CheckNowAsync(Window owner)
    {
        if (await CheckAsync(quiet: false)) await AskAsync(owner);
    }

    /// <summary>True when an update is available. Quiet checks don't show problems (no internet at sign-in is normal).</summary>
    private async Task<bool> CheckAsync(bool quiet)
    {
        if (!IsSupported || IsBusy) return false;
        IsBusy = true;
        if (!quiet) Status = Loc.Instance["UpdateChecking"];
        try
        {
            _available = await _updater.CheckAsync(Current);
            if (_available is null)
            {
                if (!quiet) Status = Loc.Instance["UpdateNone"];
                return false;
            }
            Status = string.Format(Loc.Instance["UpdateAvailable"], _available.Version.ToString(3));
            return true;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (!quiet) Status = Loc.Instance["UpdateOffline"];
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>"PandaPad 1.0.2 is available. Update now?" Nothing happens unless the user says yes.</summary>
    private async Task AskAsync(Window owner)
    {
        if (_available is not { } update || IsBusy) return;
        var version = update.Version.ToString(3);
        var dialog = new Wpf.Ui.Controls.MessageBox
        {
            Title = string.Format(Loc.Instance["UpdateTitle"], version),
            Content = new System.Windows.Controls.TextBlock
            {
                Text = string.Format(Loc.Instance["UpdateBody"], Current.ToString(3), version),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 420,
            },
            PrimaryButtonText = Loc.Instance["UpdateNow"],
            SecondaryButtonText = Loc.Instance["UpdateWhatsNew"],
            CloseButtonText = Loc.Instance["UpdateLater"],
        };
        switch (await dialog.ShowDialogAsync())
        {
            case Wpf.Ui.Controls.MessageBoxResult.Primary:
                await InstallAsync(update, owner);
                break;
            case Wpf.Ui.Controls.MessageBoxResult.Secondary:
                OpenPage(update.Page);
                break;
        }
    }

    /// <summary>
    /// Downloads and checks the new version (with a progress window), puts it in place of this
    /// program, and restarts into it. If the folder can't be written to, offers the release page.
    /// </summary>
    private async Task InstallAsync(UpdateInfo update, Window owner)
    {
        IsBusy = true;
        var progress = new UpdateProgressWindow(update.Version.ToString(3)) { Owner = owner };
        progress.Show();
        string downloaded;
        try
        {
            var folder = Path.Combine(Path.GetTempPath(), "PandaPad-update");
            downloaded = await _updater.DownloadAsync(update, folder, new Progress<double>(progress.Report), progress.Cancellation);
        }
        catch (OperationCanceledException) when (progress.Cancellation.IsCancellationRequested)
        {
            progress.Close();
            IsBusy = false;
            return;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException or IOException)
        {
            progress.Close();
            IsBusy = false;
            Status = Loc.Instance["UpdateDownloadFailed"];
            await ShowAsync(Loc.Instance["UpdateFailedTitle"], Loc.Instance["UpdateDownloadFailed"]);
            return;
        }

        var program = Environment.ProcessPath!;
        try
        {
            Updater.Install(downloaded, program);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // E.g. PandaPad.exe sits in a folder that needs administrator rights.
            progress.Close();
            IsBusy = false;
            var ask = new Wpf.Ui.Controls.MessageBox
            {
                Title = Loc.Instance["UpdateFailedTitle"],
                Content = new System.Windows.Controls.TextBlock { Text = string.Format(Loc.Instance["UpdateInstallFailed"], Path.GetDirectoryName(program)), TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
                PrimaryButtonText = Loc.Instance["UpdateOpenPage"],
                CloseButtonText = Loc.Instance["Cancel"],
            };
            if (await ask.ShowDialogAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary) OpenPage(update.Page);
            return;
        }

        progress.Close();
        try
        {
            // The new version waits for this one to close, then starts as usual.
            using (Process.Start(new ProcessStartInfo(program, UpdatedArg) { UseShellExecute = false })) { }
        }
        catch (Win32Exception)
        {
            // The new version is in place but couldn't be started (e.g. blocked by antivirus):
            // keep this one running and let the user restart PandaPad.
            IsBusy = false;
            Status = Loc.Instance["UpdateRestartYourself"];
            await ShowAsync(Loc.Instance["UpdatesTitle"], Loc.Instance["UpdateRestartYourself"]);
            return;
        }
        ((App)Application.Current).Quit();
    }

    private static Task ShowAsync(string title, string text) =>
        new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = new System.Windows.Controls.TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
            CloseButtonText = "OK",
        }.ShowDialogAsync();

    private static void OpenPage(Uri page)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true })) { }
        }
        catch (Win32Exception)
        {
            // No browser set up.
        }
    }

    /// <summary>Re-reads the texts after a language change.</summary>
    public void RaiseTexts()
    {
        Raise(nameof(CurrentText));
        if (_available is { } update) Status = string.Format(Loc.Instance["UpdateAvailable"], update.Version.ToString(3));
    }

    private void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
