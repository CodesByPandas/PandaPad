using System.Windows.Media;
using Wpf.Ui.Controls;

namespace PandaPad.Services;

/// <summary>An icon a key can show. <see cref="Key"/> is what the layout stores and the phone maps to its own icon.</summary>
public sealed record KeyIcon(string Key, SymbolRegular Symbol);

/// <summary>A key color. <see cref="Hex"/> is "" for the phone's default key color.</summary>
public sealed record KeyColor(string Hex)
{
    public bool IsDefault => Hex.Length == 0;

    public Brush Brush => IsDefault ? Brushes.Transparent : KeyCatalog.BrushOf(Hex);
}

/// <summary>
/// The icons and colors keys can use. Icon keys must match the phone's list
/// (PandaPad_mobile lib/layout/key_icons.dart); add new ones on both sides.
/// </summary>
public static class KeyCatalog
{
    public static IReadOnlyList<KeyIcon> Icons { get; } =
    [
        new("play", SymbolRegular.Play24),
        new("pause", SymbolRegular.Pause24),
        new("stop", SymbolRegular.Stop24),
        new("record", SymbolRegular.Record24),
        new("previous", SymbolRegular.Previous24),
        new("next", SymbolRegular.Next24),
        new("mic", SymbolRegular.Mic24),
        new("mic_off", SymbolRegular.MicOff24),
        new("volume_up", SymbolRegular.Speaker224),
        new("volume_down", SymbolRegular.Speaker124),
        new("volume_off", SymbolRegular.SpeakerMute24),
        new("music", SymbolRegular.MusicNote224),
        new("camera", SymbolRegular.Camera24),
        new("video", SymbolRegular.Video24),
        new("live", SymbolRegular.Live24),
        new("scene", SymbolRegular.SlideLayout24),
        new("screenshot", SymbolRegular.Screenshot24),
        new("desktop", SymbolRegular.Desktop24),
        new("window", SymbolRegular.Window24),
        new("web", SymbolRegular.Globe24),
        new("folder", SymbolRegular.Folder24),
        new("document", SymbolRegular.Document24),
        new("chat", SymbolRegular.Chat24),
        new("mail", SymbolRegular.Mail24),
        new("game", SymbolRegular.Games24),
        new("keyboard", SymbolRegular.Keyboard24),
        new("code", SymbolRegular.Code24),
        new("lightning", SymbolRegular.Flash24),
        new("star", SymbolRegular.Star24),
        new("heart", SymbolRegular.Heart24),
        new("emoji", SymbolRegular.Emoji24),
        new("home", SymbolRegular.Home24),
        new("timer", SymbolRegular.Timer24),
        new("lock", SymbolRegular.LockClosed24),
        new("power", SymbolRegular.Power24),
        new("settings", SymbolRegular.Settings24),
    ];

    /// <summary>Brand colors first (pandapad_branding), then a few clear extras.</summary>
    public static IReadOnlyList<KeyColor> Colors { get; } =
    [
        new(""),
        new("#4F8F32"), // Bamboo Green
        new("#1E1E1E"), // Panda Black
        new("#BFE0F2"), // Sweat-Drop Blue
        new("#2F6FBF"),
        new("#7B4FB3"),
        new("#D0508C"),
        new("#C8423B"),
        new("#E07B28"),
        new("#E3B23C"),
        new("#6B6B6B"),
    ];

    public static SymbolRegular SymbolOf(string iconKey) =>
        Icons.FirstOrDefault(i => i.Key == iconKey)?.Symbol ?? SymbolRegular.Empty;

    public static Brush BrushOf(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    /// <summary>Black or white, whichever reads better on <paramref name="hex"/>.</summary>
    public static Brush TextOn(string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var luminance = (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;
        return luminance > 0.55 ? Brushes.Black : Brushes.White;
    }
}
