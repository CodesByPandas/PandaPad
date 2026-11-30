using System.IO;
using PandaPad.Engine.Macros;
using Wpf.Ui.Controls;

namespace PandaPad.Services;

/// <summary>How a key's macro is named and drawn: in the editor, and the icon the phone shows.</summary>
public static class MacroTexts
{
    public static SymbolRegular SymbolOf(MacroCommand command) => command.Type switch
    {
        MacroCommand.SwitchToApp => SymbolRegular.WindowArrowUp24,
        MacroCommand.Shortcut => SymbolRegular.Keyboard24,
        MacroCommand.TypeText => SymbolRegular.TextT24,
        MacroCommand.Media => MediaSymbol(command.Target),
        MacroCommand.OpenPath => Directory.Exists(command.Target) ? SymbolRegular.Folder24 : SymbolRegular.Document24,
        _ => SymbolRegular.Flash24,
    };

    public static SymbolRegular MediaSymbol(string mediaKey) => mediaKey switch
    {
        "playPause" => SymbolRegular.Play24,
        "next" => SymbolRegular.Next24,
        "previous" => SymbolRegular.Previous24,
        "volumeUp" => SymbolRegular.Speaker224,
        "volumeDown" => SymbolRegular.Speaker124,
        _ => SymbolRegular.SpeakerMute24,
    };

    /// <summary>The key icon (from <see cref="KeyCatalog"/>, shared with the phone) a new macro key gets.</summary>
    public static string IconKeyOf(MacroCommand command) => command.Type switch
    {
        MacroCommand.SwitchToApp => "window",
        MacroCommand.Shortcut or MacroCommand.TypeText => "keyboard",
        MacroCommand.Media => command.Target switch
        {
            "playPause" => "play",
            "next" => "next",
            "previous" => "previous",
            "volumeUp" => "volume_up",
            "volumeDown" => "volume_down",
            _ => "volume_off",
        },
        MacroCommand.OpenPath => Directory.Exists(command.Target) ? "folder" : "document",
        _ => "lightning",
    };

    /// <summary>"Press Ctrl+N", "Switch to Outlook", "Type “Kind regards…”".</summary>
    public static string TitleOf(MacroCommand command)
    {
        var loc = Loc.Instance;
        return command.Type switch
        {
            MacroCommand.SwitchToApp => string.Format(loc["DoSwitchTo"], string.IsNullOrWhiteSpace(command.Name) ? command.Target : command.Name),
            MacroCommand.Shortcut => string.Format(loc["DoShortcut"], command.Text),
            MacroCommand.TypeText => string.Format(loc["DoType"], Preview(command.Text)),
            MacroCommand.Media => loc["Media_" + command.Target],
            MacroCommand.OpenPath => string.Format(loc["DoOpen"], Path.GetFileName(command.Target.TrimEnd('\\')) is { Length: > 0 } name ? name : command.Target),
            _ => command.Type,
        };
    }

    /// <summary>A second line where the title doesn't say it all: the full path.</summary>
    public static string? DetailOf(MacroCommand command) => command.Type == MacroCommand.OpenPath ? command.Target : null;

    /// <summary>A short key label: the app's name, the shortcut, the file's name…</summary>
    public static string LabelOf(MacroCommand command) => command.Type switch
    {
        MacroCommand.SwitchToApp => string.IsNullOrWhiteSpace(command.Name) ? command.Target : command.Name,
        MacroCommand.Shortcut => command.Text,
        MacroCommand.TypeText => Preview(command.Text, 18),
        MacroCommand.OpenPath => Path.GetFileNameWithoutExtension(command.Target.TrimEnd('\\')),
        _ => TitleOf(command),
    };

    /// <summary>The first line of typed text, shortened.</summary>
    private static string Preview(string text, int max = 30)
    {
        var line = text.Replace("\r", "").Split('\n')[0];
        var more = line.Length > max || line.Length < text.TrimEnd().Length;
        return (line.Length > max ? line[..max] : line) + (more ? "…" : "");
    }
}
