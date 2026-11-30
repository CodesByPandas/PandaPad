using System.Windows;
using PandaPad.Engine.Actions;
using PandaPad.Engine.Layout;
using PandaPad.Engine.Macros;
using PandaPad.Services;

namespace PandaPad;

public partial class App : Application
{
    private readonly Engine.Engine _engine = new();
    private SingleInstance? _singleInstance;
    private TrayIcon? _tray;
    private MainWindow? _window;

    public static AppSettings Settings { get; private set; } = new();

    /// <summary>Phone discovery and the phone connection, shared by all pages.</summary>
    public static ConnectionController Connection { get; private set; } = null!;

    /// <summary>The key layout editor (Buttons page); saves to %AppData%\PandaPad\layout.json.</summary>
    public static LayoutEditor Layout { get; private set; } = null!;

    /// <summary>Whether Pro is unlocked: always in builds from source, with a supporter key in the official release.</summary>
    public static ProLicense Pro { get; private set; } = null!;

    /// <summary>Runs keys' macros in the background (one at a time per key).</summary>
    private static readonly MacroRunner Macros = new();

    /// <summary>True once "Quit" was chosen, so closing the window really closes it.</summary>
    public static bool IsQuitting { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new SingleInstance(() => Dispatcher.BeginInvoke(ShowMainWindow));
        if (!_singleInstance.IsFirst)
        {
            Shutdown();
            return;
        }

        Settings = AppSettings.Load();
        Pro = new ProLicense(Settings);
        // Saves the PC id created on first run, so phones recognise this PC next time.
        Settings.Save();
        // Start with Windows is on by default, so the phone can connect right after sign-in.
        Autostart.ApplyDefault(Settings);
        Loc.Instance.LanguageCode = Settings.Language;
        BrandTheme.Apply();

        await _engine.StartAsync();

        var layouts = new LayoutStore();
        Layout = new LayoutEditor(layouts);
        // Each phone has its own layout: connecting to a phone opens its layout in the editor.
        Connection = new ConnectionController(Settings, layoutFor: Layout.LoadFor, keyCountOf: layouts.CountKeys);
        // Every saved change goes to the phone too.
        Layout.Saved += (phoneId, layout) =>
        {
            // Only to the phone the layout belongs to.
            if (Connection.ConnectedPhone?.Id == phoneId)
            {
                _ = Connection.SendLayoutAsync(layout);
                _ = Connection.SendThemeAsync(layout);
            }
            Connection.RefreshKeyCounts();
        };
        Connection.KeyPressed += RunKey;
        // The editor's key grid turns with the phone (3×4 upright, 4×3 sideways).
        Connection.OrientationChanged += landscape => Layout.IsLandscape = landscape;
        // A phone set to "follow this PC" switches light/dark together with Windows.
        BrandTheme.Changed += () =>
        {
            Layout.RaiseTheme();
            if (Connection.ConnectedPhone?.Id == Layout.PhoneId && Layout.FollowDesktopTheme)
                _ = Connection.SendThemeAsync(Layout.Layout);
        };
        _tray = new TrayIcon(open: ShowMainWindow, quit: Quit);
        Connection.ConnectionChanged += () => _tray.SetConnectedPhone(Connection.ConnectedPhone?.Name);
        Connection.Start();
        _window = new MainWindow();
        if (!e.Args.Contains(Autostart.HiddenArg)) ShowMainWindow();
    }

    /// <summary>Runs what the pressed key is set up to do. Out-of-range keys (an older layout on the phone) are ignored.</summary>
    private static void RunKey(int layer, int index)
    {
        var layers = Layout.Layout.Layers;
        if (layer < 0 || layer >= layers.Count) return;
        var buttons = layers[layer].Buttons;
        if (index < 0 || index >= buttons.Count) return;
        switch (buttons[index]?.Action)
        {
            // A macro runs in the background (typing takes a moment); pressing the key again stops it.
            case { Type: PadAction.RunMacro, Command: { } command }:
                Macros.Toggle($"{layer}:{index}", command);
                break;
            case { } action:
                ActionRunner.Run(action);
                break;
        }
    }

    private void ShowMainWindow()
    {
        _window ??= new MainWindow();
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private async void Quit()
    {
        IsQuitting = true;
        Layout.Flush();
        await Connection.DisposeAsync();
        await _engine.StopAsync();
        _window?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
