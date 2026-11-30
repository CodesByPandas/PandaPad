using System.Text.Json.Serialization;
using PandaPad.Engine.Macros;

namespace PandaPad.Engine.Layout;

/// <summary>
/// The key layout: layers, each with a fixed number of key slots. The PC owns it and
/// sends it to the phone (docs/protocol.md, "layout"). Its JSON shape is the same on
/// disk and on the wire.
/// </summary>
public sealed class PadLayout
{
    /// <summary>Keys per layer: the phone shows them as 3×4 upright or 4×3 sideways.</summary>
    public const int SlotsPerLayer = 12;

    /// <summary>The most layers a layout can have.</summary>
    public const int MaxLayers = 3;

    /// <summary>The most app layers a layout can have (Pro).</summary>
    public const int MaxAppLayers = 10;

    /// <summary>The normal layers: the phone's arrows switch between them.</summary>
    [JsonPropertyName("layers")]
    public List<PadLayer> Layers { get; set; } = [];

    /// <summary>
    /// App layers (Pro): each belongs to an app, and the phone shows it by itself while that app
    /// is in front on the PC.
    /// </summary>
    [JsonPropertyName("appLayers")]
    public List<PadLayer> AppLayers { get; set; } = [];

    /// <summary>
    /// Keys on every layer (Pro): a key here shows in the same spot on all layers, app layers
    /// too. Exactly <see cref="SlotsPerLayer"/> slots; null = not pinned.
    /// </summary>
    [JsonPropertyName("pinned")]
    public List<PadButton?> Pinned { get; set; } = [];

    /// <summary>How the phone looks. Saved with the phone's layout, sent as its own "theme" message.</summary>
    [JsonPropertyName("theme")]
    public PadTheme Theme { get; set; } = new();

    public static PadLayout CreateDefault() => new PadLayout { Layers = [PadLayer.CreateEmpty("")] }.Normalize();

    /// <summary>
    /// Repairs a layout read from disk: 1 to 3 layers, up to 10 app layers (one per app),
    /// exactly 12 slots each, no names.
    /// </summary>
    public PadLayout Normalize()
    {
        Layers ??= [];
        AppLayers ??= [];
        if (Layers.Count == 0) Layers.Add(PadLayer.CreateEmpty(""));
        Theme ??= new PadTheme();
        if (Theme.Mode != PadTheme.Custom || !PadTheme.IsHexColor(Theme.Background)) Theme.Mode = PadTheme.FollowDesktop;
        if (Layers.Count > MaxLayers) Layers.RemoveRange(MaxLayers, Layers.Count - MaxLayers);
        foreach (var layer in Layers)
        {
            // Layers aren't named any more: they're always "Layer 1, 2, 3".
            layer.Name = "";
            layer.App = null;
            layer.Buttons = FixSlots(layer.Buttons);
        }

        // An app layer needs its app, and each app has one layer.
        AppLayers = AppLayers
            .Where(l => l?.App is { } app && !string.IsNullOrWhiteSpace(app.Process))
            .DistinctBy(l => l.App!.Process, StringComparer.OrdinalIgnoreCase)
            .Take(MaxAppLayers)
            .ToList();
        foreach (var layer in AppLayers)
        {
            layer.App!.Process = layer.App.Process.Trim();
            layer.App.Name = string.IsNullOrWhiteSpace(layer.App.Name) ? layer.App.Process : layer.App.Name.Trim();
            layer.Name = "";
            layer.Buttons = FixSlots(layer.Buttons);
        }

        Pinned = FixSlots(Pinned);
        return this;
    }

    private static List<PadButton?> FixSlots(List<PadButton?>? slots)
    {
        slots ??= [];
        if (slots.Count > SlotsPerLayer) slots.RemoveRange(SlotsPerLayer, slots.Count - SlotsPerLayer);
        while (slots.Count < SlotsPerLayer) slots.Add(null);
        return slots;
    }

    /// <summary>Every key in the layout: on the layers, the app layers and the pinned ones.</summary>
    public IEnumerable<PadButton> AllButtons() =>
        Layers.Concat(AppLayers).SelectMany(l => l.Buttons).Concat(Pinned).OfType<PadButton>();

    /// <summary>
    /// The layers as the phone gets them: the normal layers, then (with Pro) the app layers, with
    /// the pinned keys (with Pro) put in their spots on every layer. Key presses from the phone
    /// are indexes into this list.
    /// </summary>
    public IReadOnlyList<ShownLayer> Shown(bool pro)
    {
        var shown = Layers.Select(l => new ShownLayer(null, WithPinned(l.Buttons, pro))).ToList();
        if (pro) shown.AddRange(AppLayers.Select(l => new ShownLayer(l.App, WithPinned(l.Buttons, pro))));
        return shown;
    }

    private IReadOnlyList<PadButton?> WithPinned(List<PadButton?> buttons, bool pro) =>
        pro ? buttons.Select((b, i) => i < Pinned.Count && Pinned[i] is { } pinned ? pinned : b).ToList() : buttons;

    /// <summary>
    /// Where the phone should be for the app in front (by process name): the index of that app's
    /// layer in <see cref="Shown"/>, or null for the normal layers. Always null without Pro.
    /// </summary>
    public int? AppLayerFor(string? process, bool pro)
    {
        if (!pro || string.IsNullOrEmpty(process)) return null;
        var index = AppLayers.FindIndex(l => string.Equals(l.App?.Process, process, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? null : Layers.Count + index;
    }
}

/// <summary>A layer as the phone shows it; <see cref="App"/> is set for an app layer.</summary>
public sealed record ShownLayer(LayerApp? App, IReadOnlyList<PadButton?> Buttons);

/// <summary>The app an app layer belongs to.</summary>
public sealed class LayerApp
{
    /// <summary>The app's process name, like "EXCEL" or "ms-teams" (as for "Switch to an app").</summary>
    [JsonPropertyName("process")]
    public string Process { get; set; } = "";

    /// <summary>A readable name ("Microsoft Excel"), shown on the PC and as the layer's title on the phone.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

public sealed class PadLayer
{
    /// <summary>Always empty: layers are shown as "Layer N". Kept so the phone's format doesn't change.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>Exactly <see cref="PadLayout.SlotsPerLayer"/> slots, row by row; null = empty key.</summary>
    [JsonPropertyName("buttons")]
    public List<PadButton?> Buttons { get; set; } = [];

    /// <summary>For an app layer: its app. Null for a normal layer.</summary>
    [JsonPropertyName("app")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LayerApp? App { get; set; }

    public static PadLayer CreateEmpty(string name) =>
        new() { Name = name, Buttons = [.. Enumerable.Repeat<PadButton?>(null, PadLayout.SlotsPerLayer)] };
}

public sealed class PadButton
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    /// <summary>An icon key from the shared catalog (e.g. "mic"); empty = no icon.</summary>
    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";

    /// <summary>Key color as "#RRGGBB"; null = the phone's default key color.</summary>
    [JsonPropertyName("color")]
    public string? Color { get; set; }

    /// <summary>
    /// A picture shown instead of <see cref="Icon"/>, as a base64 PNG (e.g. the icon of the app
    /// the key opens). Sent to the phone.
    /// </summary>
    [JsonPropertyName("image")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Image { get; set; }

    /// <summary>What pressing the key does. Stays on the PC: <see cref="LayoutStore.ToMessage"/> leaves it out.</summary>
    [JsonPropertyName("action")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PadAction? Action { get; set; }
}

public sealed class PadAction
{
    public const string OpenApp = "app";

    /// <summary>Opens a web page in the default browser.</summary>
    public const string OpenUrl = "url";

    /// <summary>Opens a file or folder with its usual app (used by macros).</summary>
    public const string OpenPath = "path";

    /// <summary>Runs <see cref="Command"/>: a shortcut, typed text, a media key… (see <see cref="MacroCommand"/>).</summary>
    public const string RunMacro = "macro";

    /// <summary>The kind of action: <see cref="OpenApp"/>, <see cref="OpenUrl"/> or <see cref="RunMacro"/>.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = OpenApp;

    /// <summary>
    /// For <see cref="OpenApp"/>: either <c>shell:AppsFolder\…</c> (an app from the Start menu,
    /// desktop or Store) or the path of a program or shortcut.
    /// For <see cref="OpenUrl"/>: an http or https address.
    /// For <see cref="OpenPath"/>: a file or folder's full path.
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = "";

    /// <summary>The app's name or the site's host, for the editor.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>For <see cref="RunMacro"/>: what the macro does.</summary>
    [JsonPropertyName("command")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MacroCommand? Command { get; set; }
}

/// <summary>Web addresses keys may open.</summary>
public static class WebAddress
{
    /// <summary>
    /// Turns what the user typed ("youtube.com", "https://…") into a full http/https address, or
    /// null if it isn't one. Other schemes (file:, javascript:, …) are refused: a key must never
    /// open anything but a web page this way, also when it comes from an imported file.
    /// </summary>
    public static Uri? Parse(string? text)
    {
        var value = text?.Trim() ?? "";
        if (value.Length == 0 || value.Length > 2048 || value.Any(char.IsWhiteSpace)) return null;
        if (!value.Contains("://", StringComparison.Ordinal)) value = "https://" + value;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && uri.Host.Length > 0
            && (uri.Host.Contains('.') || uri.IsLoopback)
            // No "user:password@" part: it's a phishing trick, and "mailto:a@b.com" would
            // otherwise sneak through as https://mailto:a@b.com, quietly opening b.com.
            && uri.UserInfo.Length == 0
            ? uri
            : null;
    }

    /// <summary>"youtube.com" for https://www.youtube.com/watch?v=…, as a short key label.</summary>
    public static string ShortName(Uri uri) =>
        uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
}

/// <summary>The phone's look, chosen on the PC (Mobile theme page).</summary>
public sealed class PadTheme
{
    /// <summary>The phone is light or dark like this PC's Windows setting.</summary>
    public const string FollowDesktop = "desktop";

    /// <summary>The phone uses <see cref="Background"/>.</summary>
    public const string Custom = "custom";

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = FollowDesktop;

    /// <summary>"#RRGGBB"; kept even while following the PC, so switching back restores it.</summary>
    [JsonPropertyName("background")]
    public string Background { get; set; } = "#1E1E1E";

    public static bool IsHexColor(string? value) =>
        value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    /// <summary>Whether text on <paramref name="hex"/> should be white (a dark color) rather than black.</summary>
    public static bool IsDark(string hex)
    {
        var r = Convert.ToInt32(hex[1..3], 16);
        var g = Convert.ToInt32(hex[3..5], 16);
        var b = Convert.ToInt32(hex[5..7], 16);
        return (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255 < 0.5;
    }
}
