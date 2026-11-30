using WinForms = System.Windows.Forms;

namespace PandaPad.Services;

/// <summary>
/// The notification-area icon. Left click opens the window; right click shows
/// "Open PandaPad" and "Quit". It is a WinForms NotifyIcon because that one
/// lives without any window, so it also works when PandaPad starts hidden.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private readonly WinForms.ToolStripMenuItem _openItem;
    private readonly WinForms.ToolStripMenuItem _quitItem;

    public TrayIcon(Action open, Action quit)
    {
        _openItem = new WinForms.ToolStripMenuItem(string.Empty, null, (_, _) => open());
        _openItem.Font = new System.Drawing.Font(_openItem.Font, System.Drawing.FontStyle.Bold);
        _quitItem = new WinForms.ToolStripMenuItem(string.Empty, null, (_, _) => quit());

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.AddRange([_openItem, new WinForms.ToolStripSeparator(), _quitItem]);

        using var iconStream = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/pandapad.ico")).Stream;
        _icon = new WinForms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(iconStream, WinForms.SystemInformation.SmallIconSize),
            Text = "PandaPad",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Left) open();
        };

        UpdateLabels();
        Loc.Instance.LanguageChanged += UpdateLabels;
    }

    /// <summary>Shows the connected phone when hovering the tray icon.</summary>
    public void SetConnectedPhone(string? phoneName)
    {
        var text = phoneName is null ? "PandaPad" : $"PandaPad · {phoneName}";
        // NotifyIcon.Text is limited to 127 characters.
        _icon.Text = text.Length > 127 ? text[..127] : text;
    }

    private void UpdateLabels()
    {
        _openItem.Text = Loc.Instance["TrayOpen"];
        _quitItem.Text = Loc.Instance["TrayQuit"];
    }

    public void Dispose()
    {
        Loc.Instance.LanguageChanged -= UpdateLabels;
        _icon.Visible = false;
        _icon.Dispose();
    }
}
