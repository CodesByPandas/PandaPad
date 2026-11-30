using System.Text.Json.Serialization;
using PandaPad.Engine.Layout;

namespace PandaPad.Engine.Macros;

/// <summary>
/// A macro: the one command a key runs (<see cref="PadAction.RunMacro"/>), stored with the key.
/// Which fields count depends on <see cref="Type"/>.
/// </summary>
public sealed class MacroCommand
{
    /// <summary>Brings an open app to the front. <see cref="Target"/> is its process name ("OUTLOOK"), <see cref="Name"/> a readable name.</summary>
    public const string SwitchToApp = "switchTo";

    /// <summary>Presses a key combination. <see cref="Keys"/> are the virtual-key codes, modifiers first; <see cref="Text"/> shows it ("Ctrl+Shift+M").</summary>
    public const string Shortcut = "shortcut";

    /// <summary>Types <see cref="Text"/> into the app in front.</summary>
    public const string TypeText = "type";

    /// <summary>A media or volume key. <see cref="Target"/> is one of <see cref="MediaKeys"/>.</summary>
    public const string Media = "media";

    /// <summary>Opens a file or folder. <see cref="Target"/> is its full path.</summary>
    public const string OpenPath = "openPath";

    public const int MaxTextLength = 2000;

    /// <summary>The media keys a command can press.</summary>
    public static IReadOnlyList<string> MediaKeys { get; } =
        ["playPause", "next", "previous", "volumeUp", "volumeDown", "mute"];

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("target")]
    public string Target { get; set; } = "";

    /// <summary>A readable name for <see cref="Target"/> (the app's name), for the editor.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("keys")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? Keys { get; set; }

    /// <summary>Repairs a command read from a file (e.g. an imported layout).</summary>
    public MacroCommand Normalize()
    {
        Type ??= "";
        Target = (Target ?? "").Trim();
        Name ??= "";
        Text ??= "";
        if (Text.Length > MaxTextLength) Text = Text[..MaxTextLength];
        Keys = Type == Shortcut ? Keys?.Where(k => k is > 0 and < 255).Distinct().Take(5).ToList() : null;
        return this;
    }

    /// <summary>Whether this version can run the command as it is (also checked for imported files).</summary>
    [JsonIgnore]
    public bool IsUsable => Type switch
    {
        SwitchToApp => IsProcessName(Target),
        Shortcut => Keys is { Count: > 0 },
        TypeText => Text.Length > 0,
        Media => MediaKeys.Contains(Target),
        OpenPath => Target.Length > 0,
        _ => false,
    };

    /// <summary>A process name as Windows shows it ("OUTLOOK", "ms-teams"), without a path.</summary>
    public static bool IsProcessName(string value) =>
        value.Length is > 0 and <= 100 && value.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|']) < 0;
}
