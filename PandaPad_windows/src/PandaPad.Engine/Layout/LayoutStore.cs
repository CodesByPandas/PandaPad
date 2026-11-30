using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PandaPad.Engine.Layout;

/// <summary>
/// Keeps one key layout per phone, in %AppData%\PandaPad\layouts\&lt;phone id&gt;.json.
/// </summary>
public sealed partial class LayoutStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _folder;

    /// <summary>The single layout of earlier versions; the first phone to connect inherits it.</summary>
    private readonly string _legacyFile;

    public LayoutStore(string? baseFolder = null)
    {
        var root = baseFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PandaPad");
        _folder = Path.Combine(root, "layouts");
        _legacyFile = Path.Combine(root, "layout.json");
    }

    /// <summary>The layout of <paramref name="phoneId"/>; empty (one layer, no keys) for a phone seen for the first time.</summary>
    public PadLayout Load(string phoneId)
    {
        var path = FileFor(phoneId);
        AdoptLegacyLayout(path);
        try
        {
            if (File.Exists(path))
                return (JsonSerializer.Deserialize<PadLayout>(File.ReadAllText(path)) ?? PadLayout.CreateDefault()).Normalize();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // A damaged file must not stop the app. Keep it aside so the user's work isn't overwritten.
            TryBackUp(path);
        }
        return PadLayout.CreateDefault();
    }

    public void Save(string phoneId, PadLayout layout)
    {
        var path = FileFor(phoneId);
        Directory.CreateDirectory(_folder);
        // Write to a temp file first, so a crash mid-write can't leave a half-written layout.
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(layout, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>How many keys are set up for the phone, over all its layers (0 if it has no layout yet).</summary>
    public int CountKeys(string phoneId)
    {
        var path = FileFor(phoneId);
        if (!File.Exists(path)) return File.Exists(_legacyFile) && !AnyLayoutSaved() ? Count(_legacyFile) : 0;
        return Count(path);
    }

    private static int Count(string path)
    {
        try
        {
            var layout = JsonSerializer.Deserialize<PadLayout>(File.ReadAllText(path));
            return layout?.Normalize().AllButtons().Count() ?? 0;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>
    /// The phone id comes from the network, so it never goes into a path as is: plain ids
    /// (letters, digits, - and _) are used directly, anything else is hashed.
    /// </summary>
    private string FileFor(string phoneId)
    {
        var name = SafeId().IsMatch(phoneId)
            ? phoneId
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(phoneId)))[..32].ToLowerInvariant();
        return Path.Combine(_folder, name + ".json");
    }

    private bool AnyLayoutSaved() => Directory.Exists(_folder) && Directory.EnumerateFiles(_folder, "*.json").Any();

    /// <summary>The first phone to connect after updating gets the layout made before layouts were per phone.</summary>
    private void AdoptLegacyLayout(string path)
    {
        if (File.Exists(path) || !File.Exists(_legacyFile) || AnyLayoutSaved()) return;
        try
        {
            Directory.CreateDirectory(_folder);
            File.Move(_legacyFile, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Left in place; it will be tried again next time.
        }
    }

    private static void TryBackUp(string path)
    {
        try { File.Copy(path, path + ".broken", overwrite: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex SafeId();

    /// <summary>
    /// The layout as the "layout" message for the phone: the layers as <see cref="PadLayout.Shown"/>
    /// lists them (app layers marked "app", with the app's name as their title). Actions are
    /// left out: the phone only reports which key was pressed, and the PC decides what that does.
    /// The theme goes in its own message (it also changes when Windows switches light/dark).
    /// "columns" and "rows" give the grid size.
    /// </summary>
    public static string ToMessage(PadLayout layout, bool pro)
    {
        var layers = new JsonArray();
        foreach (var shown in layout.Shown(pro))
        {
            var buttons = new JsonArray();
            foreach (var button in shown.Buttons)
            {
                var node = button is null ? null : JsonSerializer.SerializeToNode(button)!.AsObject();
                node?.Remove("action");
                buttons.Add(node);
            }
            var layer = new JsonObject { ["name"] = shown.App?.Name ?? "", ["buttons"] = buttons };
            if (shown.App is not null) layer["app"] = true;
            layers.Add(layer);
        }
        // The grid as the phone is held upright; held sideways, the phone swaps columns and rows.
        var grid = layout.ShownGrid(pro);
        return new JsonObject { ["type"] = "layout", ["columns"] = grid.Columns, ["rows"] = grid.Rows, ["layers"] = layers }.ToJsonString();
    }

    /// <summary>
    /// The "appLayer" message: the phone shows that layer (an index into the layout's layers)
    /// because its app is in front, or goes back to its normal layers for null.
    /// </summary>
    public static string AppLayerMessage(int? layer) =>
        new JsonObject { ["type"] = "appLayer", ["layer"] = layer }.ToJsonString();

    /// <summary>
    /// The "theme" message: the phone gets a resolved look, not the mode, so it never needs to
    /// know this PC's settings. <paramref name="pcIsDark"/> is this PC's current light/dark mode.
    /// </summary>
    public static string ThemeMessage(PadTheme theme, bool pcIsDark)
    {
        var custom = theme.Mode == PadTheme.Custom && PadTheme.IsHexColor(theme.Background);
        var dark = custom ? PadTheme.IsDark(theme.Background) : pcIsDark;
        return new JsonObject
        {
            ["type"] = "theme",
            ["brightness"] = dark ? "dark" : "light",
            ["background"] = custom ? theme.Background : null,
        }.ToJsonString();
    }
}
