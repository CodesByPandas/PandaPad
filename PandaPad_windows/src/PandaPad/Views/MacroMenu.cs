using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PandaPad.Engine.Macros;
using PandaPad.Services;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>What was picked in the "Add macro" menu: an app or website to open, or a command.</summary>
/// <param name="App">Open this app (name, and what opens it); the key shows the app's icon.</param>
/// <param name="Website">Open this web page.</param>
/// <param name="Command">Run this command.</param>
/// <param name="IconSource">A program whose icon the key shows (the app a "switch to" key brings up).</param>
public sealed record MacroPick((string Name, string Target)? App = null, Uri? Website = null, MacroCommand? Command = null, string? IconSource = null);

/// <summary>
/// The "Add macro" menu of the Buttons page: pick what the key should do, then the dialog for
/// it asks the details (which app, which keys, what text…).
/// </summary>
public static class MacroMenu
{
    /// <summary>Opens the menu under <paramref name="anchor"/>; <paramref name="chosen"/> gets the finished pick.</summary>
    public static void Show(FrameworkElement anchor, Action<MacroPick> chosen)
    {
        var owner = Window.GetWindow(anchor);
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string text, SymbolRegular icon, Func<Window?, MacroPick?> ask) =>
            menu.Items.Add(Item(text, icon, () =>
            {
                if (ask(owner) is { } pick) chosen(pick);
            }));

        Add("StepOpenApp", SymbolRegular.Apps24, AskOpenApp);
        Add("StepOpenUrl", SymbolRegular.Globe24, AskWebsite);
        Add("StepSwitchTo", SymbolRegular.WindowArrowUp24, AskSwitchTo);
        Add("StepShortcut", SymbolRegular.Keyboard24, owner => Command(AskShortcut(owner)));
        Add("StepType", SymbolRegular.TextT24, owner => Command(AskText(owner)));
        var media = Item("StepMedia", SymbolRegular.MusicNote224, null);
        foreach (var key in MacroCommand.MediaKeys)
        {
            media.Items.Add(Item("Media_" + key, MacroTexts.MediaSymbol(key), () =>
                chosen(new MacroPick(Command: new MacroCommand { Type = MacroCommand.Media, Target = key }))));
        }
        menu.Items.Add(media);
        Add("StepOpenFile", SymbolRegular.Document24, owner => Command(AskFile(owner)));
        Add("StepOpenFolder", SymbolRegular.Folder24, owner => Command(AskFolder(owner)));
        menu.IsOpen = true;
    }

    private static MacroPick? Command(MacroCommand? command) => command is null ? null : new MacroPick(Command: command);

    private static System.Windows.Controls.MenuItem Item(string textKey, SymbolRegular icon, Action? run)
    {
        var item = new System.Windows.Controls.MenuItem { Header = Loc.Instance[textKey], Icon = new SymbolIcon { Symbol = icon } };
        if (run is not null) item.Click += (_, _) => run();
        return item;
    }

    private static MacroPick? AskOpenApp(Window? owner)
    {
        var picker = new AppPickerWindow { Owner = owner };
        return picker.ShowDialog() == true && picker.Result is { } app ? new MacroPick(App: app) : null;
    }

    private static MacroPick? AskWebsite(Window? owner)
    {
        var dialog = new WebsiteWindow { Owner = owner };
        return dialog.ShowDialog() == true && dialog.Result is { } url ? new MacroPick(Website: url) : null;
    }

    private static MacroPick? AskSwitchTo(Window? owner)
    {
        var picker = new RunningAppWindow { Owner = owner };
        return picker.ShowDialog() == true && picker.Result is { } app
            ? new MacroPick(Command: new MacroCommand { Type = MacroCommand.SwitchToApp, Target = app.ProcessName, Name = app.Name }, IconSource: app.ExePath)
            : null;
    }

    private static MacroCommand? AskShortcut(Window? owner)
    {
        var dialog = new ShortcutWindow { Owner = owner };
        return dialog.ShowDialog() == true && dialog.Result is { } shortcut
            ? new MacroCommand { Type = MacroCommand.Shortcut, Keys = shortcut.Keys, Text = shortcut.Text }
            : null;
    }

    private static MacroCommand? AskText(Window? owner)
    {
        var dialog = new TextPromptWindow(
            Loc.Instance["TypeTextTitle"], Loc.Instance["TypeTextHint"], "",
            multiline: true, isValid: _ => true, maxLength: MacroCommand.MaxTextLength) { Owner = owner };
        return dialog.ShowDialog() == true ? new MacroCommand { Type = MacroCommand.TypeText, Text = dialog.Result } : null;
    }

    private static MacroCommand? AskFile(Window? owner)
    {
        var dialog = new OpenFileDialog
        {
            Filter = $"{Loc.Instance["AllFiles"]}|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        return dialog.ShowDialog(owner) == true ? new MacroCommand { Type = MacroCommand.OpenPath, Target = dialog.FileName } : null;
    }

    private static MacroCommand? AskFolder(Window? owner)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) };
        return dialog.ShowDialog(owner) == true ? new MacroCommand { Type = MacroCommand.OpenPath, Target = dialog.FolderName } : null;
    }
}
